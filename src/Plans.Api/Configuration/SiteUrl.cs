namespace Plans.Api.Configuration;

internal static class SiteUrlSetting
{
    /// <summary>The <c>SITE_URL</c> setting; null unless it is an HTTP or HTTPS address with no user name in it.</summary>
    public static Uri? SiteUrl(this IConfiguration configuration) =>
        Uri.TryCreate(configuration["SITE_URL"], UriKind.Absolute, out var url)
            && url.Scheme is "http" or "https" && url.UserInfo.Length == 0
            ? url
            : null;
}
