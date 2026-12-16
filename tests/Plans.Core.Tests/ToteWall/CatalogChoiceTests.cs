using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Tests.Engine;

namespace Plans.Core.Tests.ToteWall;

/// <summary>EP-Plan-Engine/CR-34: the chosen catalog row and its facts, written out by the shared reference code.</summary>
public class CatalogChoiceTests
{
    [Fact]
    public void CR34_AC1_TheDefaultToteWallReturnsGreenmadeWithThreeFacts()
    {
        var inputs = ToteWallTestKit.InputsOf(ToteWallTestKit.Case("TW-GC-01"));

        var choice = Assert.Single(ToteWallTestKit.Configure(inputs).Reference!.Choices).Value;

        Assert.Equal("greenmade-27", choice.Id);
        Assert.Equal(InMemoryReferenceDataProvider.Greenmade27.DisplayName, choice.Name);
        Assert.Equal(
            [("Rim width", "20 1/4\""), ("Depth", "30\""), ("Height with lid", "14 1/2\"")],
            choice.Facts.Select(f => (f.Label, f.Text)));
        Assert.Equal("Measured from a real tote", choice.Note);
        Assert.Equal("tote", ToteWallTestKit.Configure(inputs).Reference!.Choices.Keys.Single());
    }

    [Fact]
    public void CR34_AC2_AnUnverifiedToteHasTheSameFactsAndNoNote()
    {
        var hdx = InMemoryReferenceDataProvider.Hdx27;
        var reference = new ReferenceValues([KeyValuePair.Create("tote", hdx)], []);

        var choice = reference.Choices["tote"];

        Assert.False(hdx.Verified);
        Assert.Equal(["Rim width", "Depth", "Height with lid"], choice.Facts.Select(f => f.Label));
        Assert.Null(choice.Note);
    }

    [Fact]
    public void CR34_AC3_ACustomToteSizeHasNoEntry()
    {
        var inputs = new Dictionary<string, string>(ToteWallTestKit.InputsOf(ToteWallTestKit.Case("TW-GC-01")));
        inputs["tote"] = "custom";
        inputs["customRimWidth"] = "20.25";
        inputs["customDepth"] = "24";
        inputs["customHeight"] = "14.5";
        inputs["customLipHeight"] = "12.875";

        Assert.Empty(ToteWallTestKit.Configure(inputs).Reference!.Choices);
    }

    [Fact]
    public void CR34_AC4_NoCatalogInputMeansNoChoices()
    {
        // test-sheet@1 has no catalogue input; configure it through the engine, not ReferenceValues.Empty.
        var engine = new PlanEngine(new PlanCatalog([new TestSheetPlan()]), new InMemoryReferenceDataProvider([], [SheetGoodsTests.Plywood]));

        var configured = engine.Configure(TestSheetPlan.Id, null, RawInputs.Empty);

        Assert.Empty(configured.Reference!.Choices);
    }
}
