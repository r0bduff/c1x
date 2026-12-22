namespace Plans.Api.Configuration;

/// <summary><c>SITE_URL</c>, the address emailed links point at.</summary>
internal static class SiteUrlSetting
{
    /// <summary>Null when it is missing or isn't a plain HTTP or HTTPS address.</summary>
    public static Uri? SiteUrl(this IConfiguration configuration) =>
        Uri.TryCreate(configuration["SITE_URL"], UriKind.Absolute, out var url)
            && url.Scheme is "http" or "https" && url.UserInfo.Length == 0 ? url : null;
}
