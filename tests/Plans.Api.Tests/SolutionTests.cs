namespace Plans.Api.Tests;

/// <summary>What `dotnet test Plans.sln` (and so CI's test step) runs.</summary>
public class SolutionTests
{
    [Fact]
    public void ST05_AC4_TheUatChecksAreNotInTheSolution()
    {
        // tests/Plans.Uat.Tests calls the real UAT site; it must only run when asked for by path.
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "Plans.sln")))
            folder = folder.Parent;
        Assert.NotNull(folder);

        var solution = File.ReadAllText(Path.Combine(folder.FullName, "Plans.sln"));

        Assert.Contains("Plans.Api.Tests", solution);
        Assert.DoesNotContain("Plans.Uat.Tests", solution);
    }
}
