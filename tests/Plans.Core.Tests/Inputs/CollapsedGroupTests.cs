using Plans.Core.Inputs;
using Plans.Core.Plans.ToteWall;

namespace Plans.Core.Tests.Inputs;

/// <summary>EP-Plan-Engine/CR-19: a plan can declare an input group collapsed ("More options").</summary>
public class CollapsedGroupTests
{
    private static NumberInput Number(string key, string group, int order) => new()
    {
        Key = key, Label = key, Group = group, Order = order,
        Unit = NumberUnit.Inches, Min = 1, Max = 5, Step = 1, Default = 1,
    };

    [Fact]
    public void CR19_AC1_ADeclaredGroupIsCollapsedAndGroupsKeepFormOrder()
    {
        // Declared out of order on purpose: the group of the lowest Order comes first.
        var schema = new InputSchema([Number("extra", "Extras", 30), Number("width", "Size", 10), Number("depth", "Size", 20)],
            collapsedGroups: ["Extras"]);

        Assert.Equal([new InputGroup("Size", false), new InputGroup("Extras", true)], schema.Groups);
        Assert.Empty(schema.Check());
    }

    [Fact]
    public void CR19_AC2_NoDeclarationLeavesEveryGroupOpen()
    {
        var schema = new InputSchema([Number("width", "Size", 10), Number("extra", "Extras", 20)]);

        Assert.All(schema.Groups, g => Assert.False(g.Collapsed));
        Assert.Equal(["Size", "Extras"], schema.Groups.Select(g => g.Name));
    }

    [Fact]
    public void CR19_AC3_ADeclarationNamingAGroupNoInputUsesFailsTheSchemaCheck()
    {
        var schema = new InputSchema([Number("width", "Size", 10)], collapsedGroups: ["Extas"]);

        var problem = Assert.Single(schema.Check());
        Assert.Contains("Extas", problem.Message);
    }

    [Fact]
    public void CR19_AC4_TheToteWallCollapsesBuildOnly()
    {
        var groups = ToteWallInputs.Schema().Groups;

        Assert.Equal(["Size", "Spacing", "Tote", "Build", "Room"], groups.Select(g => g.Name));
        Assert.Equal(["Build"], groups.Where(g => g.Collapsed).Select(g => g.Name));
    }
}
