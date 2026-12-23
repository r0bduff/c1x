using System.Text.Json;

namespace Plans.Api.Support;

public sealed class TurnstileVerifier(HttpClient client, IConfiguration configuration)
{
    public const string SecretKeySetting = "TURNSTILE_SECRET_KEY";
    public const string SiteKeySetting = "TURNSTILE_SITE_KEY";
    private const string SiteverifyUrl = "https://challenges.cloudflare.com/turnstile/v0/siteverify";
    private readonly string? secret = configuration[SecretKeySetting];

    public async Task<bool> VerifyAsync(string? token, string? address, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(secret))
            return true;
        if (string.IsNullOrWhiteSpace(token) || token.Length > 2048)
            return false;

        var fields = new Dictionary<string, string> { ["secret"] = secret, ["response"] = token };
        if (address is not null)
            fields.Add("remoteip", address);

        using var content = new FormUrlEncodedContent(fields);
        try
        {
            using var response = await client.PostAsync(SiteverifyUrl, content, cancellationToken);
            if (!response.IsSuccessStatusCode)
                return false;

            using var body = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var result = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken);
            return result.RootElement.ValueKind == JsonValueKind.Object &&
                result.RootElement.TryGetProperty("success", out var success) &&
                success.ValueKind == JsonValueKind.True;
        }
        catch (Exception error) when (
            error is HttpRequestException or JsonException ||
            error is OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return false;
        }
    }
}
