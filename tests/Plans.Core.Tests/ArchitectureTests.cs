using Plans.Core.Units;

namespace Plans.Core.Tests;

/// <summary>Layer rules from CLAUDE.md §3: Plans.Core depends on nothing but .NET itself.</summary>
public class ArchitectureTests
{
    [Fact]
    public void ST02_AC4_CoreReferencesOnlyTheDotNetRuntime()
    {
        var core = typeof(InchFormatter).Assembly;

        var foreign = core.GetReferencedAssemblies()
            .Select(a => a.Name!)
            .Where(name => !name.StartsWith("System", StringComparison.Ordinal)
                        && name != "netstandard"
                        && name != "mscorlib")
            .ToList();

        Assert.Empty(foreign);
    }
}
