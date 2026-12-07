using System.Xml.Linq;
using Plans.Core.Units;

namespace Plans.Core.Tests;

/// <summary>Layer rules from CLAUDE.md §3: Plans.Core depends on nothing but .NET itself.</summary>
public class ArchitectureTests
{
    // Read the project files themselves: an unused reference never shows up in the compiled
    // assembly, so the assembly check below can't catch it on its own. Directory.Build.props
    // is imported by every project, Core included, so a reference there would reach Core too.
    [Theory]
    [InlineData("Plans.Core.csproj")]
    [InlineData("Directory.Build.props")]
    public void ST02_AC4_CoreProjectFilesHaveNoPackageOrProjectReferences(string file)
    {
        var project = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "ProjectFiles", file));

        var references = project.Descendants()
            .Where(e => e.Name.LocalName is "PackageReference" or "ProjectReference")
            .Select(e => (string?)e.Attribute("Include"))
            .ToList();

        Assert.Empty(references);
    }

    [Fact]
    public void ST02_AC4_CoreAssemblyReferencesOnlyTheDotNetRuntime()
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
