using Plans.Core.Engine;
using Plans.Core.Layout;
using Plans.Core.Reference;
using Plans.Core.Results;
using Plans.Core.Shopping;
using Plans.Core.Tests.Engine;
using Plans.Core.Tests.ToteWall;

namespace Plans.Core.Tests.Shopping;

/// <summary>EP-Plan-Engine/CR-25: the shopping list the engine makes from the buy list, hardware and reference parts.</summary>
public class ShoppingListTests
{
    private static ConfigureResult Default() =>
        ToteWallTestKit.Configure(ToteWallTestKit.InputsOf(ToteWallTestKit.Case("TW-GC-01")));

    private static ShoppingList Shopping(ConfigureResult result) => result.Shopping ?? throw new InvalidOperationException("no shopping list");

    private static IReadOnlyList<string> LumberIds(string goldenId) =>
        Shopping(ToteWallTestKit.Configure(ToteWallTestKit.InputsOf(ToteWallTestKit.Case(goldenId)))).Groups[0].Lines.Select(l => l.Id).ToList();

    [Fact]
    public void DF006_AC1_TheSameStockAtAnotherBoardLengthGetsAnotherLineId()
    {
        var eightFoot = LumberIds("TW-GC-01");
        var sixteenFoot = LumberIds("TW-GC-05");

        Assert.Contains("2x4@96", eightFoot);
        Assert.Contains("2x4@192", sixteenFoot);
        Assert.DoesNotContain("2x4@192", eightFoot);
    }

    [Fact]
    public void DF006_AC2_EveryLineIdInOneListIsUnique()
    {
        foreach (var id in new[] { "TW-GC-01", "TW-GC-05" })
        {
            var ids = LumberIds(id);
            Assert.Equal(ids.Count, ids.Distinct().Count());
        }
    }

    [Fact]
    public void CR25_AC1_TheMaterialsLinesAreTheBuyListThenTheHardware()
    {
        var result = Default();
        var materials = Shopping(result).Groups[0];

        Assert.Equal("materials", materials.Key);
        Assert.Equal("Lumber and hardware", materials.Title);
        Assert.Equal(
            result.Layout!.BuyList.Select(b => (ShoppingListBuilder.LumberId(b), b.Count)).Concat([("screw-3in", 1), ("screw-2-5in", 2)]),
            materials.Lines.Select(l => (l.Id, l.Quantity)));
        Assert.Equal([ShoppingUnit.Each, ShoppingUnit.Each, ShoppingUnit.Box, ShoppingUnit.Box], materials.Lines.Select(l => l.Unit));
    }

    [Fact]
    public void CR25_Req2_HardwareIsBoughtInWholeBoxesAndNamesTheBox()
    {
        var screws = Shopping(Default()).Groups[0].Lines.Single(l => l.Id == "screw-3in");

        // 52 screws, boxes of 100.
        Assert.Equal((1, ShoppingUnit.Box, "3 in construction screws, box of 100"), (screws.Quantity, screws.Unit, screws.Item));
        Assert.Equal("Frames and braces", screws.Use);
    }

    [Fact]
    public void CR25_Req2_HardwareWithNoBoxSizeIsBoughtByThePiece()
    {
        var data = new InMemoryReferenceDataProvider([InMemoryReferenceDataProvider.Greenmade27],
            [InMemoryReferenceDataProvider.TwoByFour, ToteWallTestKit.TwoByFourTreated],
            hardware: [.. InMemoryReferenceDataProvider.DefaultHardware.Select(h => h with { BoxSize = null })]);

        var screws = Shopping(ToteWallTestKit.Configure(ToteWallTestKit.InputsOf(ToteWallTestKit.Case("TW-GC-01")), data))
            .Groups[0].Lines.Single(l => l.Id == "screw-3in");

        Assert.Equal((52, ShoppingUnit.Each, "3 in construction screws"), (screws.Quantity, screws.Unit, screws.Item));
    }

    [Fact]
    public void CR25_AC2_TheTotesAreOneReferenceLineWithTheTotalAndTheNote()
    {
        var reference = Shopping(Default()).Groups[1];

        Assert.Equal(("reference", "Totes", "Skip if you have totes"), (reference.Key, reference.Title, reference.Note));
        var totes = Assert.Single(reference.Lines);
        Assert.Equal(("greenmade-27", 20, "Greenmade 27 gal (Costco)"), (totes.Id, totes.Quantity, totes.Item));
        Assert.Equal(["costco"], totes.Links.Select(l => l.Store));
    }

    [Fact]
    public void CR25_AC2_ACustomToteHasNoReferenceGroup()
    {
        var raw = ToteWallTestKit.InputsOf(ToteWallTestKit.Case("TW-GC-01")).ToDictionary(p => p.Key, p => p.Value);
        raw["tote"] = "custom";
        raw["customRimWidth"] = "20.25"; raw["customDepth"] = "30"; raw["customHeight"] = "14.5"; raw["customLipHeight"] = "12.875";

        var groups = Shopping(ToteWallTestKit.Configure(raw)).Groups;

        Assert.Equal(["materials"], groups.Select(g => g.Key));
    }

    [Fact]
    public void CR25_AC3_EveryLineHasAPriceAndEveryBoardLineBothStores()
    {
        var shopping = Shopping(Default());
        var lines = shopping.Groups.SelectMany(g => g.Lines).ToList();

        Assert.All(lines, line => Assert.True(line.PriceEach > 0, $"{line.Id} has no price"));
        var boards = shopping.Groups[0].Lines.Take(2);
        Assert.All(boards, line => Assert.Equal(["home-depot", "lowes"], line.Links.Select(l => l.Store)));
        Assert.Equal("8 ft board", boards.First().Item);   // the offer's own name wins over the stock's
    }

    [Fact]
    public void CR25_AC4_TheEstimateIsTheMaterialsLinesOnly()
    {
        var shopping = Shopping(Default());

        var materials = shopping.Groups[0].Lines.Sum(l => l.Quantity * l.PriceEach);
        Assert.Equal(materials, shopping.Estimate);
        Assert.NotEqual(materials + shopping.Groups[1].Lines.Sum(l => l.Quantity * l.PriceEach), shopping.Estimate);
    }

    [Fact]
    public void CR25_AC6_AStockLengthWithNoPriceFailsNamingTheStock()
    {
        var unpriced = InMemoryReferenceDataProvider.TwoByFour with { Offers = new Dictionary<decimal, Offer>() };
        var data = new InMemoryReferenceDataProvider([InMemoryReferenceDataProvider.Greenmade27], [unpriced, ToteWallTestKit.TwoByFourTreated]);

        var error = Assert.Throws<InvalidOperationException>(() =>
            ToteWallTestKit.Configure(ToteWallTestKit.InputsOf(ToteWallTestKit.Case("TW-GC-01")), data));

        Assert.Contains("stock \"2x4\" at 96\"", error.Message);
    }

    [Fact]
    public void CR25_AC6_HardwareAndTotesWithNoPriceOrLinkFailNamingThem()
    {
        var inputs = ToteWallTestKit.InputsOf(ToteWallTestKit.Case("TW-GC-01"));
        InMemoryReferenceDataProvider With(ToteSpec tote, IEnumerable<HardwareSpec>? hardware = null) => new(
            [tote], [InMemoryReferenceDataProvider.TwoByFour, ToteWallTestKit.TwoByFourTreated], hardware: hardware);

        var noHardware = Assert.Throws<InvalidOperationException>(() =>
            ToteWallTestKit.Configure(inputs, With(InMemoryReferenceDataProvider.Greenmade27, [])));
        var noTotePrice = Assert.Throws<InvalidOperationException>(() =>
            ToteWallTestKit.Configure(inputs, With(InMemoryReferenceDataProvider.Greenmade27 with { Offer = null })));
        var noLink = Assert.Throws<InvalidOperationException>(() =>
            ToteWallTestKit.Configure(inputs, With(InMemoryReferenceDataProvider.Greenmade27 with { Offer = new(799, []) })));

        Assert.Contains("hardware \"screw-3in\"", noHardware.Message);
        Assert.Contains("tote \"greenmade-27\"", noTotePrice.Message);
        Assert.Contains("tote \"greenmade-27\"", noLink.Message);
    }

    /// <summary>A test plan's list of only hardware: no boards, no totes.</summary>
    private static ShoppingList HardwareList(HardwareSpec spec, params HardwareItem[] items) => ShoppingListBuilder.Build(
        "test-plan", ShoppingText.Default, new BoardLayout([], []), new PlanResult { Hardware = items }, ReferenceValues.Empty,
        new InMemoryReferenceDataProvider([], [], hardware: [.. InMemoryReferenceDataProvider.DefaultHardware, spec]));

    private static readonly Offer NoPrice = InMemoryReferenceDataProvider.PricedOffer(0);

    [Fact]
    public void CR37_AC6_TheWeatherstripShowsTheFeetNeededWithLinksAndNoPrice()
    {
        var shopping = HardwareList(new("foam-weatherstrip", null, NoPrice),
            new("screw-3in", "3 in construction screws", 52, HardwareUnit.Each),
            new("foam-weatherstrip", "Foam weatherstrip", 18, HardwareUnit.Feet));

        var line = shopping.Groups[0].Lines.Single(l => l.Id == "foam-weatherstrip");
        Assert.Equal((18, ShoppingUnit.Feet, (int?)null, "Foam weatherstrip"), (line.Quantity, line.Unit, line.PriceEach, line.Item));
        Assert.Equal(["home-depot", "lowes"], line.Links.Select(l => l.Store));
        Assert.Equal(1198, shopping.Estimate);   // the screws' one box only
    }

    [Theory]
    [InlineData("closure-strip", HardwareUnit.Feet)]
    [InlineData("foam-weatherstrip", HardwareUnit.Each)]   // only a line of feet needed goes without a price
    public void CR37_AC6_AnyOtherUnpricedItemFailsNamingIt(string code, HardwareUnit unit)
    {
        var error = Assert.Throws<InvalidOperationException>(() => HardwareList(new(code, null, NoPrice), new HardwareItem(code, code, 3, unit)));

        Assert.Contains($"hardware \"{code}\"", error.Message);
    }

    [Fact]
    public void CR25_AC7_ARequestThatFailsValidationHasNoShopping()
    {
        var result = ToteWallTestKit.Configure(ToteWallTestKit.InputsOf(ToteWallTestKit.Case("TW-GC-08")));

        Assert.Equal(ConfigureOutcome.Invalid, result.Outcome);
        Assert.Null(result.Shopping);
    }

    [Fact]
    public void CR25_Req7_TheGoldenCaseMatchesTheDefaultTotesWallsList()
    {
        var golden = ToteWallTestKit.Case("TW-GC-25");
        var expected = golden.GetProperty("expected").GetProperty("shopping");
        var result = ToteWallTestKit.Configure(ToteWallTestKit.InputsOf(golden));

        var shopping = Shopping(result);
        Assert.Equal(
            expected.GetProperty("groups").EnumerateArray().Select(g => (
                g.GetProperty("key").GetString(), g.GetProperty("title").GetString(), g.TryGetProperty("note", out var note) ? note.GetString() : null,
                g.GetProperty("lines").EnumerateArray().Select(l => (
                    l.GetProperty("id").GetString(), l.GetProperty("quantity").GetInt32(), l.GetProperty("unit").GetString()!.ToLowerInvariant()))
                    .ToList())),
            shopping.Groups.Select(g => (g.Key, g.Title, g.Note,
                g.Lines.Select(l => (l.Id, l.Quantity, l.Unit.ToString().ToLowerInvariant())).ToList())));
        Assert.All(shopping.Groups.SelectMany(g => g.Lines), line => Assert.True(line.PriceEach > 0));
    }
}
