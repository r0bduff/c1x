using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Sockets;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Plans.Api.Contracts;

namespace Plans.Api.Configuration;

/// <summary>
/// <c>RateLimiting:Configure</c> settings (ST-08 Req 4): how many configure calls one client
/// may make per fixed window. Both must be 1 or more, or the app refuses to start.
/// </summary>
public sealed class ConfigureRateLimitOptions
{
    public const string Section = "RateLimiting:Configure";

    [Range(1, int.MaxValue)]
    public int PermitLimit { get; set; } = 120;

    [Range(1, int.MaxValue)]
    public int WindowSeconds { get; set; } = 60;
}

/// <summary>
/// Fixed window rate limits per client IP for endpoints that opt in. Over the limit → 429.
/// </summary>
public static class ConfigureRateLimit
{
    /// <summary>The policy name the configure action opts into.</summary>
    public const string Policy = "configure";

    /// <summary>Tool reads use the configure limits with their own per-client budget.</summary>
    public const string ToolPolicy = "tools";

    /// <summary><c>GET /api/v1/me</c>: 60 a minute per network address (EP-Paid-Plans/ST-01 Req 6).</summary>
    public const string MePolicy = "me";

    /// <summary>10 PDFs a minute per network address: each takes about as much work as 100 configures (EP-Builds-and-Guide/ST-08).</summary>
    public const string PdfPolicy = "pdf";
    public const string UnlockPolicy = "unlock";
    public const string PlansBackPolicy = "plans-back";

    /// <summary>10 and 30 a minute per network address (EP-Paid-Plans/ST-02 Req 2, 4).</summary>
    public const string CheckoutPolicy = "checkout";
    public const string ClaimPolicy = "claim";

    /// <summary>10 build saves an hour per network address (EP-Paid-Plans/ST-09 Req 2).</summary>
    public const string SaveBuildPolicy = "save-build";

    /// <summary>The line past a PDF email's limits (EP-Builds-and-Guide/ST-12 Req 4).</summary>
    public const string TryInAnHour = "Too many tries. Try again in an hour.";

    /// <summary>120 progress writes and size changes a minute per device (EP-Paid-Plans/ST-09 Req 4, DF-010 Req 2).</summary>
    public const string ProgressPolicy = "build-progress";

    /// <summary><c>POST /api/v1/support</c>: 5 an hour per network address (EP-Paid-Plans/ST-11 Req 6).</summary>
    public const string SupportPolicy = "support";

    /// <summary><c>POST /api/v1/share-your-build</c>: 5 an hour per network address, its own count
    /// (EP-Site-Shell/ST-16 Req 11).</summary>
    public const string ShareYourBuildPolicy = "share-your-build";

    /// <summary>Set by Cloudflare to the visitor's IP; the tunnel is the only way in (CLAUDE.md §4.11).</summary>
    public const string ClientIpHeader = "CF-Connecting-IP";

    public static IServiceCollection AddConfigureRateLimit(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ConfigureRateLimitOptions>()
            .Bind(configuration.GetSection(ConfigureRateLimitOptions.Section))
            .ValidateDataAnnotations();   // Program.cs reads them once at start-up

        services.AddSingleton(_ => PartitionedRateLimiter.Create<string, string>(
            email => FixedWindow(email, 3, TimeSpan.FromHours(1))));

        services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.OnRejected = WriteProblem;
            limiter.AddPolicy(Policy, ConfigureWindow);
            limiter.AddPolicy(ToolPolicy, ConfigureWindow);
            limiter.AddPolicy(UnlockPolicy, http => FixedWindow(ClientKey(http), 20, TimeSpan.FromHours(1)));
            limiter.AddPolicy(PlansBackPolicy, http => FixedWindow(ClientKey(http), 3, TimeSpan.FromMinutes(1)));
            limiter.AddPolicy(CheckoutPolicy, http => FixedWindow(ClientKey(http), 10, TimeSpan.FromMinutes(1)));
            limiter.AddPolicy(ClaimPolicy, http => FixedWindow(ClientKey(http), 30, TimeSpan.FromMinutes(1)));
            limiter.AddPolicy(SaveBuildPolicy, http => FixedWindow(ClientKey(http), 10, TimeSpan.FromHours(1)));
            limiter.AddPolicy(ProgressPolicy, http => FixedWindow(
                http.Request.DeviceKey() is { Length: > 0 and <= 64 } key ? key : ClientKey(http), 120, TimeSpan.FromMinutes(1)));
            limiter.AddPolicy(MePolicy, http => FixedWindow(ClientKey(http), 60, TimeSpan.FromMinutes(1)));
            limiter.AddPolicy(PdfPolicy, http => FixedWindow(ClientKey(http), 10, TimeSpan.FromMinutes(1)));
            limiter.AddPolicy(SupportPolicy, http => FixedWindow(ClientKey(http), 5, TimeSpan.FromHours(1)));
            limiter.AddPolicy(ShareYourBuildPolicy, http => FixedWindow(ClientKey(http), 5, TimeSpan.FromHours(1)));
        });

        return services;

        static RateLimitPartition<string> ConfigureWindow(HttpContext http)
        {
            var options = http.RequestServices.GetRequiredService<IOptions<ConfigureRateLimitOptions>>().Value;
            return FixedWindow(ClientKey(http), options.PermitLimit, TimeSpan.FromSeconds(options.WindowSeconds));
        }
    }

    /// <summary>
    /// Who is calling: the <c>CF-Connecting-IP</c> header when it holds an IP address, otherwise
    /// the connection's remote address. Written in normal form, so one address is one key. IPv6 counts by its first
    /// 64 bits: one home or server gets all the addresses under them, so counting each would be no limit.
    /// </summary>
    internal static string ClientKey(HttpContext http)
    {
        if (!IPAddress.TryParse(ClientAddress(http), out var address))
            return "unknown";
        if (address.IsIPv4MappedToIPv6)
            address = address.MapToIPv4();
        return address.AddressFamily == AddressFamily.InterNetworkV6
            ? $"{new IPAddress([.. address.GetAddressBytes().AsSpan(0, 8), .. new byte[8]])}/64"
            : address.ToString();
    }

    internal static string? ClientAddress(HttpContext http)
    {
        var header = http.Request.Headers[ClientIpHeader].ToString().Trim();
        if (IPAddress.TryParse(header, out var forwarded))
            return forwarded.ToString();

        return http.Connection.RemoteIpAddress?.ToString();
    }

    private static RateLimitPartition<string> FixedWindow(string key, int permits, TimeSpan window) =>
        RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permits,
            Window = window,
            QueueLimit = 0,
        });

    private static async ValueTask WriteProblem(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var http = context.HttpContext;
        if (http.Request.Path.StartsWithSegments("/api/v1/plans-back", StringComparison.OrdinalIgnoreCase))
        {
            http.Response.StatusCode = StatusCodes.Status202Accepted;
            return;
        }
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
            http.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(System.Globalization.CultureInfo.InvariantCulture);

        if (http.Request.Path.StartsWithSegments("/api/v1/unlock", StringComparison.OrdinalIgnoreCase))
        {
            await http.Response.WriteAsJsonAsync(UnlockLockoutDto.Reply, cancellationToken);
            return;
        }

        await http.RequestServices.GetRequiredService<IProblemDetailsService>().WriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            ProblemDetails =
            {
                Status = StatusCodes.Status429TooManyRequests,
                Title = "Too many requests",
                Detail = http.Request.Path.Value?.EndsWith("/pdf/email", StringComparison.OrdinalIgnoreCase) == true ? TryInAnHour
                    : http.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName == Policy
                        ? "Too many configure calls from this address. Wait a moment and try again."
                        : "Too many requests from this address. Wait a moment and try again.",
            },
        });
    }
}
