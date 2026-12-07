using System.Xml.Linq;
using Plans.Core.Engine;
using Plans.Core.Reference;

namespace Plans.Core.Tests.Engine;

/// <summary>EP-Plan-Engine/ST-05.AC10: Core stays reference-free, and the fakes stay in the tests.</summary>
public class EngineArchitectureTests
{
    private static readonly System.Reflection.Assembly Core = typeof(IPlanGenerator).Assembly;

    [Fact]
    public void ST05_AC10_CoreReferencesNoPackagesOrProjects()
    {
        // The same checks as ST02_AC4, repeated here so AC10 is proven on its own, now that Core
        // has the plan contract: the project file declares nothing, and the compiled assembly
        // references only .NET itself.
        var project = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "ProjectFiles", "Plans.Core.csproj"));
        Assert.DoesNotContain(project.Descendants(), e => e.Name.LocalName is "PackageReference" or "ProjectReference");

        Assert.All(Core.GetReferencedAssemblies(), a =>
            Assert.True(a.Name!.StartsWith("System", StringComparison.Ordinal) || a.Name is "netstandard" or "mscorlib", a.Name));
    }

    [Fact]
    public void ST05_AC10_TheFakePlanAndInMemoryProviderLiveInTheTestProject()
    {
        Assert.Equal(typeof(EngineArchitectureTests).Assembly, typeof(TestShelfPlan).Assembly);
        Assert.Equal(typeof(EngineArchitectureTests).Assembly, typeof(InMemoryReferenceDataProvider).Assembly);
        Assert.NotEqual(Core, typeof(TestShelfPlan).Assembly);
    }

    [Fact]
    public void ST05_AC10_CoreHasNoPlanOrReferenceDataProviderOfItsOwn()
    {
        var implementations = Core.GetTypes()
            .Where(t => !t.IsInterface && (typeof(IPlanGenerator).IsAssignableFrom(t) || typeof(IReferenceDataProvider).IsAssignableFrom(t)))
            .Select(t => t.FullName);

        Assert.Empty(implementations);
    }
}
