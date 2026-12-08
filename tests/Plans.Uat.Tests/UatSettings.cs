namespace Plans.Uat.Tests;

/// <summary>
/// Where UAT is and how to get past Cloudflare Access (EP-Release-Pipeline/ST-05, RP-D21). Read
/// from environment variables that live only on Robert's machine, never in the repo. Values are
/// never printed: a problem names the variable, not its value.
/// </summary>
public sealed record UatSettings(Uri BaseUrl, string AccessClientId, string AccessClientSecret, string ExpectedVersion)
{
    public const string UrlVariable = "C1X_UAT_URL";
    public const string ClientIdVariable = "C1X_UAT_CF_ACCESS_CLIENT_ID";
    public const string ClientSecretVariable = "C1X_UAT_CF_ACCESS_CLIENT_SECRET";
    public const string ExpectedVersionVariable = "C1X_EXPECTED_VERSION";

    /// <summary>Reads the settings from the process environment.</summary>
    public static UatSettings FromEnvironment() => From(Environment.GetEnvironmentVariable);

    /// <summary>
    /// Reads the settings through <paramref name="read"/>. Throws one exception naming every
    /// missing variable (and nothing else), so one run tells Robert everything to set.
    /// </summary>
    public static UatSettings From(Func<string, string?> read)
    {
        string? Get(string name) => read(name) is { } value && !string.IsNullOrWhiteSpace(value) ? value.Trim() : null;

        var url = Get(UrlVariable);
        var id = Get(ClientIdVariable);
        var secret = Get(ClientSecretVariable);
        var version = Get(ExpectedVersionVariable);

        var missing = new[] { (UrlVariable, url), (ClientIdVariable, id), (ClientSecretVariable, secret), (ExpectedVersionVariable, version) }
            .Where(v => v.Item2 is null)
            .Select(v => v.Item1)
            .ToList();
        if (missing.Count > 0)
            throw new InvalidOperationException(
                $"Missing environment variable(s): {string.Join(", ", missing)}. " +
                "Set them as Windows user environment variables and open a new terminal (docs/qa/README.md). " +
                $"{ExpectedVersionVariable} is the build to check, e.g. 0.3.0-rc.1.");

        // The checks call /api/v1/..., so the address must be the site root: a path would be dropped.
        if (!Uri.TryCreate(url, UriKind.Absolute, out var baseUrl)
            || (baseUrl.Scheme != Uri.UriSchemeHttps && baseUrl.Scheme != Uri.UriSchemeHttp)
            || baseUrl.AbsolutePath != "/" || baseUrl.Query != "")
            throw new InvalidOperationException($"{UrlVariable} must be the site's root address, e.g. https://c1x-uat.duffhome.net (no path).");

        return new UatSettings(baseUrl, id!, secret!, version!);
    }

    /// <summary>Never shows the id or secret, e.g. in a failed assertion that prints this record.</summary>
    public override string ToString() => $"UatSettings {{ BaseUrl = {BaseUrl}, ExpectedVersion = {ExpectedVersion} }}";
}
