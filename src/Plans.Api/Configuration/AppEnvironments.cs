namespace Plans.Api.Configuration;

/// <summary>Environment names beyond ASP.NET's built-in Development/Staging/Production.</summary>
public static class AppEnvironments
{
    /// <summary>The private test copy of the site (RP-D14): <c>ASPNETCORE_ENVIRONMENT=UAT</c>.</summary>
    public const string Uat = "UAT";
}
