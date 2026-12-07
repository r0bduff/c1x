namespace Plans.Uat.Tests;

/// <summary>
/// ST-05 AC3: missing variables are named, values never shown. These need no UAT site, so they
/// pass on any machine (and are not in the UAT collection, so a missing variable doesn't fail them).
/// </summary>
public class UatSettingsTests
{
    private const string Secret = "s3cr3t-value-never-printed";

    private static readonly Dictionary<string, string?> All = new()
    {
        [UatSettings.UrlVariable] = "https://c1x-uat.duffhome.net",
        [UatSettings.ClientIdVariable] = "id-value-never-printed.access",
        [UatSettings.ClientSecretVariable] = Secret,
        [UatSettings.ExpectedVersionVariable] = "9.8.7-rc.6",
    };

    private static Func<string, string?> Without(params string[] names) =>
        name => names.Contains(name) ? null : All[name];

    [Fact]
    public void ST05_AC3_AllSetReadsThemAll()
    {
        var settings = UatSettings.From(name => All[name]);

        Assert.Equal(new Uri("https://c1x-uat.duffhome.net"), settings.BaseUrl);
        Assert.Equal("9.8.7-rc.6", settings.ExpectedVersion);
        Assert.DoesNotContain(Secret, settings.ToString());
        Assert.DoesNotContain("id-value-never-printed", settings.ToString());
    }

    [Theory]
    [InlineData(UatSettings.UrlVariable)]
    [InlineData(UatSettings.ClientIdVariable)]
    [InlineData(UatSettings.ClientSecretVariable)]
    [InlineData(UatSettings.ExpectedVersionVariable)]
    public void ST05_AC3_AMissingVariableIsNamedWithoutAnyValue(string missing)
    {
        var error = Assert.Throws<InvalidOperationException>(() => UatSettings.From(Without(missing)));

        Assert.Contains(missing, error.Message);
        foreach (var value in All.Values)
            Assert.DoesNotContain(value!, error.Message);
    }

    [Fact]
    public void ST05_AC3_EveryMissingVariableIsNamedAtOnce()
    {
        var error = Assert.Throws<InvalidOperationException>(() => UatSettings.From(_ => "  "));

        Assert.Contains($"{UatSettings.UrlVariable}, {UatSettings.ClientIdVariable}, {UatSettings.ClientSecretVariable}, {UatSettings.ExpectedVersionVariable}", error.Message);
    }

    [Theory]
    [InlineData("c1x-uat-no-scheme")]
    [InlineData("ftp://c1x-uat.example")]
    [InlineData("https://c1x-uat.example/sub-path")]
    public void ST05_AC3_ABadUrlIsNamedWithoutItsValue(string url)
    {
        var error = Assert.Throws<InvalidOperationException>(() =>
            UatSettings.From(name => name == UatSettings.UrlVariable ? url : All[name]));

        Assert.Contains(UatSettings.UrlVariable, error.Message);
        Assert.DoesNotContain(url, error.Message);
    }

    [Fact]
    public void ST05_AC3_ATrailingSlashIsFine()
    {
        Assert.Equal("/", UatSettings.From(name => name == UatSettings.UrlVariable ? "https://c1x-uat.duffhome.net/" : All[name]).BaseUrl.AbsolutePath);
    }
}
