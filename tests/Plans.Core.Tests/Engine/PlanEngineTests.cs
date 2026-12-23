using System.Text.Json;
using System.Text.Json.Serialization;
using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;
using static Plans.Core.Tests.Engine.InMemoryReferenceDataProvider;

namespace Plans.Core.Tests.Engine;

/// <summary>EP-Plan-Engine/ST-05 Req 5, AC4–AC9: the configure pipeline, run on <c>test-shelf@1</c>.</summary>
public class PlanEngineTests
{
    private static PlanEngine Engine(params IPlanGenerator[] plans) =>
        new(new PlanCatalog(plans.Length == 0 ? [new TestShelfPlan()] : plans), InMemoryReferenceDataProvider.Default());

    private static RawInputs Raw(params (string Key, string Value)[] values) =>
        new() { Values = values.ToDictionary(v => v.Key, v => v.Value) };

    private static ConfigureResult Configure(params (string Key, string Value)[] values) =>
        Engine().Configure(TestShelfPlan.Id, null, Raw(values));

    // ---- AC4 NotFound ---------------------------------------------------------------------------

    [Theory]
    [InlineData("no-such-plan", null)]
    [InlineData("no-such-plan", 1)]
    [InlineData("test-shelf", 2)]
    [InlineData("test-shelf", 0)]
    [InlineData("TEST-SHELF", null)]
    public void ST05_AC4_UnknownPlanOrVersionIsNotFound(string id, int? version)
    {
        var result = Engine().Configure(id, version, RawInputs.Empty);

        Assert.Equal(ConfigureOutcome.NotFound, result.Outcome);
        Assert.Null(result.Plan);
        Assert.Null(result.Result);
        Assert.Null(result.Reference);
        Assert.Empty(result.Inputs);
        Assert.Empty(result.Notices);
        Assert.Empty(result.Validation);
    }

    // ---- AC5 / AC6 Ok and Invalid ---------------------------------------------------------------

    [Fact]
    public void ST05_AC5_SlightlyWideIsOkWithAWarningAndAResult()
    {
        var result = Configure(("width", "40"));

        Assert.Equal(ConfigureOutcome.Ok, result.Outcome);
        Assert.NotNull(result.Result);
        Assert.NotEmpty(result.Result.Parts);
        var warning = Assert.Single(result.Validation);
        Assert.Equal(ValidationSeverity.Warning, warning.Severity);
        Assert.Equal("SHELF_SAG", warning.Code);
        Assert.Equal("width", warning.InputKey);
        Assert.Equal("test-shelf@1", result.Plan!.ToString());
        Assert.Equal("40", result.Inputs["width"]);
        Assert.NotNull(result.Reference);
    }

    [Fact]
    public void ST05_AC6_TooWideIsInvalidWithTheErrorAndNoResult()
    {
        var result = Configure(("width", "46"));

        Assert.Equal(ConfigureOutcome.Invalid, result.Outcome);
        Assert.Null(result.Result);
        var error = Assert.Single(result.Validation);
        Assert.Equal(ValidationSeverity.Error, error.Severity);
        Assert.Equal("SHELF_TOO_WIDE", error.Code);
        Assert.Equal("width", error.InputKey);

        // Everything but the result is still returned, so the form can show what to fix (PE-D14).
        Assert.Equal("test-shelf@1", result.Plan!.ToString());
        Assert.Equal("46", result.Inputs["width"]);
        Assert.Equal("3", result.Inputs["shelves"]);
        Assert.NotNull(result.Reference);
        Assert.Equal(Greenmade27, result.Reference.Totes["tote"]);
        Assert.Equal(["1x12"], result.Reference.Stock.Keys);
    }

    [Fact]
    public void ST05_Req5_InvalidStillReturnsTheNormalizerNotices()
    {
        var result = Configure(("width", "46.2"), ("colour", "red"));

        Assert.Equal(ConfigureOutcome.Invalid, result.Outcome);
        Assert.Equal("46", result.Inputs["width"]);
        Assert.Collection(result.Notices,
            n => { Assert.Equal("width", n.InputKey); Assert.Equal(InputNoticeKind.Snapped, n.Kind); },
            n => { Assert.Equal("colour", n.InputKey); Assert.Equal(InputNoticeKind.Ignored, n.Kind); });
    }

    [Fact]
    public void ST05_Req5_NoMessagesIsOk()
    {
        var result = Configure(("width", "36"));

        Assert.Equal(ConfigureOutcome.Ok, result.Outcome);
        Assert.Empty(result.Validation);
        Assert.Empty(result.Notices);
        Assert.NotNull(result.Result);
    }

    [Fact]
    public void ST05_Req2_GenerateIsNotCalledWhenThereIsAnError()
    {
        var spy = new SpyPlan(ValidationSeverity.Error);

        var result = Engine(spy).Configure(SpyPlan.Id, null, RawInputs.Empty);

        Assert.Equal(ConfigureOutcome.Invalid, result.Outcome);
        Assert.Equal(1, spy.ValidateCalls);
        Assert.Equal(0, spy.GenerateCalls);
    }

    [Fact]
    public void ST05_Req2_GenerateIsCalledOnceWhenThereAreOnlyWarnings()
    {
        var spy = new SpyPlan(ValidationSeverity.Warning);

        var result = Engine(spy).Configure(SpyPlan.Id, null, RawInputs.Empty);

        Assert.Equal(ConfigureOutcome.Ok, result.Outcome);
        Assert.Equal(1, spy.GenerateCalls);
        Assert.Same(spy.Generated, result.Result);
    }

    [Fact]
    public void ST05_Req3_ThePlanIsGivenTheSnapshotThatIsReturned()
    {
        var spy = new SpyPlan();

        var result = Engine(spy).Configure(SpyPlan.Id, null, RawInputs.Empty);

        Assert.Same(result.Reference, spy.ValidatedWith);
        Assert.Same(result.Reference, spy.GeneratedWith);
    }

    // ---- Versions -------------------------------------------------------------------------------

    [Fact]
    public void ST05_Req5_NoVersionUsesTheLatestAndAVersionUsesThatOne()
    {
        var engine = Engine(new TestShelfPlan(1), new TestShelfPlan(2));

        Assert.Equal(2, engine.Configure(TestShelfPlan.Id, null, RawInputs.Empty).Plan!.Version);
        Assert.Equal(1, engine.Configure(TestShelfPlan.Id, 1, RawInputs.Empty).Plan!.Version);
    }

    // ---- AC7 Determinism ------------------------------------------------------------------------

    [Fact]
    public void ST05_AC7_SameInputsTwiceGiveIdenticalResultsThatPassTheChecker()
    {
        (string, string)[] raw = [("width", "40"), ("shelves", "4"), ("finish", "painted"), ("tote", "hdx-27"), ("ceilingHeight", "60")];

        var first = Engine().Configure(TestShelfPlan.Id, null, Raw(raw));
        var second = Engine().Configure(TestShelfPlan.Id, null, Raw(raw));

        Assert.Equal(ConfigureOutcome.Ok, first.Outcome);
        Assert.Equal(Json(first), Json(second));
        Assert.Empty(PlanResultChecker.Check(first.Result!));
    }

    [Fact]
    public void ST05_AC7_TheJsonComparisonSeesEveryPartOfTheResult()
    {
        // Guards the AC7 check itself: if the JSON left something out (e.g. a cut, through its
        // abstract base type), two different results could still compare equal.
        var json = Json(Configure(("tote", "hdx-27")));

        Assert.Contains("\"Diameter\":1", json);              // the hole in the left side
        Assert.Contains("\"Rows\":", json);                   // the table summary
        Assert.Contains("\"HeightWithLid\":15.25", json);     // the snapshot
        Assert.Contains("\"SCR-158\"", json);                 // the hardware
        Assert.NotEqual(Json(Configure(("width", "30"))), Json(Configure(("width", "30.5"))));
        Assert.NotEqual(Json(Configure(("tote", "hdx-27"))), Json(Configure(("tote", "greenmade-27"))));
    }

    [Theory]
    [InlineData("12", "1", "natural", "greenmade-27", null)]
    [InlineData("36", "5", "painted", "hdx-27", "48")]
    [InlineData("44", "3", "natural", "custom", null)]
    public void ST05_Req6_TestShelfResultsPassTheChecker(string width, string shelves, string finish, string tote, string? ceiling)
    {
        var values = new List<(string, string)> { ("width", width), ("shelves", shelves), ("finish", finish), ("tote", tote) };
        if (ceiling is not null)
            values.Add(("ceilingHeight", ceiling));

        var result = Configure([.. values]);

        Assert.Equal(ConfigureOutcome.Ok, result.Outcome);
        Assert.Empty(PlanResultChecker.Check(result.Result!));
    }

    // ---- AC8 / AC9 Reference snapshot -----------------------------------------------------------

    [Fact]
    public void ST05_AC8_AToteCatalogRefPutsThatTotesSpecInTheSnapshot()
    {
        var result = Configure(("tote", "hdx-27"));

        var (key, tote) = Assert.Single(result.Reference!.Totes);
        Assert.Equal("tote", key);
        Assert.Equal(Hdx27, tote);
        Assert.Same(OneByTwelve, Assert.Single(result.Reference.Stock).Value);
    }

    [Fact]
    public void ST05_AC8_TheDefaultToteIsInTheSnapshotWhenNoneIsSent() =>
        Assert.Equal(Greenmade27, Configure().Reference!.Totes["tote"]);

    [Fact]
    public void ST05_AC8_CustomPutsNoToteInTheSnapshot()
    {
        var result = Configure(("tote", "custom"), ("customToteHeight", "18"));

        Assert.Equal(ConfigureOutcome.Ok, result.Outcome);
        Assert.Empty(result.Reference!.Totes);
        Assert.Equal(["1x12"], result.Reference.Stock.Keys);   // declared stock is still there
        Assert.Equal("18", result.Inputs["customToteHeight"]);
    }

    [Fact]
    public void ST05_AC8_TheSnapshotDrivesTheResult()
    {
        // HDX is 15.25" tall with its lid: shelves are spaced 16.25" apart; a custom 18" tote, 19".
        var hdx = Configure(("tote", "hdx-27"), ("shelves", "2"));
        var custom = Configure(("tote", "custom"), ("customToteHeight", "18"), ("shelves", "2"));

        Assert.Equal(16.25m, hdx.Result!.Parts.Single(p => p.Id == "shelf-2").Min.Y);
        Assert.Equal(19m, custom.Result!.Parts.Single(p => p.Id == "shelf-2").Min.Y);
    }

    [Fact]
    public void ST05_AC9_RetiredToteFallsBackToTheDefaultWithAnInvalidNotice()
    {
        Assert.NotNull(InMemoryReferenceDataProvider.Default().ToteById(RetiredTote.Id));   // it exists, just retired

        var result = Configure(("tote", RetiredTote.Id));

        var notice = Assert.Single(result.Notices);
        Assert.Equal("tote", notice.InputKey);
        Assert.Equal(InputNoticeKind.Invalid, notice.Kind);
        Assert.Equal(RetiredTote.Id, notice.RawValue);
        Assert.Equal("greenmade-27", notice.UsedValue);
        Assert.Equal("greenmade-27", result.Inputs["tote"]);
        Assert.Equal(Greenmade27, Assert.Single(result.Reference!.Totes).Value);
        Assert.Equal(ConfigureOutcome.Ok, result.Outcome);
    }

    [Fact]
    public void ST05_Req5_UnknownToteFallsBackToTheDefaultToo()
    {
        var result = Configure(("tote", "nope"));

        Assert.Equal(InputNoticeKind.Invalid, Assert.Single(result.Notices).Kind);
        Assert.Equal(Greenmade27, result.Reference!.Totes["tote"]);
    }

    [Fact]
    public void ST05_Req5_RetiredDefaultToteStillResolvesById()
    {
        // A plan's default may be retired later (PE-D12): lookups by id include retired rows,
        // so the default keeps working, while users can no longer pick it by name.
        var plan = new SpyPlan(toteDefault: RetiredTote.Id);

        var result = Engine(plan).Configure(SpyPlan.Id, null, RawInputs.Empty);

        Assert.Equal(RetiredTote, result.Reference!.Totes["tote"]);
    }

    [Fact]
    public void ST05_Req5_SendingARetiredDefaultBackGivesNoNotice()
    {
        // Review fix: the canonical inputs (and so a shared URL) carry tote=<default>. Once that
        // default is retired, reloading the URL must not say "X isn't available, so X was used".
        var plan = new SpyPlan(toteDefault: RetiredTote.Id);

        var result = Engine(plan).Configure(SpyPlan.Id, null, Raw(("tote", RetiredTote.Id)));

        Assert.Empty(result.Notices);
        Assert.Equal(RetiredTote, result.Reference!.Totes["tote"]);
    }

    [Fact]
    public void ST05_Req5_ARetiredToteThatIsNotThisPlansDefaultIsStillRefused()
    {
        var plan = new SpyPlan(toteDefault: RetiredTote.Id);

        var result = Engine(plan).Configure(SpyPlan.Id, null, Raw(("tote", "hdx-27")));
        Assert.Empty(result.Notices);

        var other = Configure(("tote", RetiredTote.Id));   // test-shelf's default is greenmade-27
        Assert.Equal(InputNoticeKind.Invalid, Assert.Single(other.Notices).Kind);
    }

    [Fact]
    public void ST05_Req2_ANullValidationMessageFailsNamingThePlan()
    {
        var plan = new SpyPlan(nullMessage: true);

        var error = Assert.Throws<InvalidOperationException>(() => Engine(plan).Configure(SpyPlan.Id, null, RawInputs.Empty));

        Assert.Contains("spy-plan@1", error.Message);
    }

    [Fact]
    public void ST05_Req5_AnUnsupportedCatalogFromAnotherCatalogImplementationFailsNamingThePlan()
    {
        // PlanCatalog refuses such a plan at startup; the engine must not rely on that alone.
        var schema = new InputSchema(
            [new CatalogRefInput { Key = "bin", Label = "Bin", Group = "g", Order = 1, Catalog = "bins", Default = "small" }]);
        var engine = new PlanEngine(new SinglePlanCatalog(new StubPlan("bin-wall", 1, schema)), InMemoryReferenceDataProvider.Default());

        var error = Assert.Throws<InvalidOperationException>(() => engine.Configure("bin-wall", null, RawInputs.Empty));

        Assert.Contains("bin-wall@1", error.Message);
        Assert.Contains("\"bins\"", error.Message);
    }

    [Fact]
    public void ST05_Req5_ConfigureResultNamesTheMissingArgument()
    {
        var identity = new TestShelfPlan().Identity;
        var inputs = new Dictionary<string, string>();

        var error = Assert.Throws<ArgumentNullException>(() =>
            ConfigureResult.Ok(identity, inputs, [], [], ReferenceValues.Empty, result: null!));

        Assert.Equal("result", error.ParamName);
    }

    [Fact]
    public void ST05_Req5_CatalogRefsInsideGroupsAndHiddenOnesAreHandled()
    {
        var plan = new SpyPlan(withBoxes: true);
        var raw = new RawInputs
        {
            Values = new Dictionary<string, string> { ["tote"] = "custom" },
            Groups = new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string>>>
            {
                ["boxes"] =
                [
                    new Dictionary<string, string> { ["lidded"] = "true", ["boxTote"] = "hdx-27" },
                    new Dictionary<string, string> { ["lidded"] = "false", ["boxTote"] = "hdx-27" },   // hidden: not resolved
                    new Dictionary<string, string> { ["lidded"] = "true" },                             // default
                ],
            },
        };

        var result = Engine(plan).Configure(SpyPlan.Id, null, raw);

        Assert.Equal(["boxes[0].boxTote", "boxes[2].boxTote"], result.Reference!.Totes.Keys);
        Assert.Equal(Hdx27, result.Reference.Totes["boxes[0].boxTote"]);
        Assert.Equal(Greenmade27, result.Reference.Totes["boxes[2].boxTote"]);
    }

    [Fact]
    public void ST05_Req5_DeclaredStockMissingFromReferenceDataFailsNamingPlanAndStock()
    {
        var plan = new SpyPlan(stockIds: ["2x4", "4x4"]);

        var error = Assert.Throws<InvalidOperationException>(() => Engine(plan).Configure(SpyPlan.Id, null, RawInputs.Empty));

        Assert.Contains("spy-plan@1", error.Message);
        Assert.Contains("\"4x4\"", error.Message);
    }

    [Fact]
    public void ST05_Req5_DefaultToteMissingFromReferenceDataFailsNamingPlanAndTote()
    {
        var plan = new SpyPlan(toteDefault: "vanished-tote");

        var error = Assert.Throws<InvalidOperationException>(() => Engine(plan).Configure(SpyPlan.Id, null, RawInputs.Empty));

        Assert.Contains("spy-plan@1", error.Message);
        Assert.Contains("\"vanished-tote\"", error.Message);
    }

    [Fact]
    public void ST05_Req5_TheRequirementSignatureTakesValuesAndGroupsSeparately()
    {
        var result = Engine().Configure(TestShelfPlan.Id, null,
            new Dictionary<string, string> { ["width"] = "40" }, rawGroups: null);

        Assert.Equal(ConfigureOutcome.Ok, result.Outcome);
        Assert.Equal("40", result.Inputs["width"]);
    }

    // ---- helpers --------------------------------------------------------------------------------

    /// <summary>
    /// Serializes with each abstract-typed value (a <see cref="Cut"/>, <see cref="SummaryValue"/> or
    /// <see cref="SummaryCell"/>) written as its runtime type, so nothing is left out of the comparison.
    /// </summary>
    internal static string Json(ConfigureResult result) => JsonSerializer.Serialize(result, JsonOptions);

    private static readonly JsonSerializerOptions JsonOptions = new() { Converters = { new RuntimeTypeConverterFactory() } };

    private sealed class RuntimeTypeConverterFactory : JsonConverterFactory
    {
        public override bool CanConvert(Type typeToConvert) => typeToConvert.IsAbstract && typeToConvert.IsClass;

        public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
            (JsonConverter)Activator.CreateInstance(typeof(RuntimeTypeConverter<>).MakeGenericType(typeToConvert))!;
    }

    private sealed class RuntimeTypeConverter<T> : JsonConverter<T> where T : class
    {
        public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            throw new NotSupportedException();

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            writer.WriteString("$type", value.GetType().Name);
            writer.WritePropertyName("value");
            JsonSerializer.Serialize(writer, value, value.GetType(), options);
            writer.WriteEndObject();
        }
    }

    /// <summary>A catalog that skips <see cref="PlanCatalog"/>'s startup checks.</summary>
    private sealed class SinglePlanCatalog(IPlanGenerator plan) : IPlanCatalog
    {
        public IReadOnlyList<IPlanGenerator> List() => [plan];
        public IReadOnlyList<PlanIdentity> Listed() => [plan.Identity];
        public IPlanGenerator? Get(string id) => id == plan.Identity.Id ? plan : null;
        public IPlanGenerator? Get(string id, int version) => version == plan.Identity.Version ? Get(id) : null;
    }

    /// <summary>Records what the engine hands it; validation returns one message of the given severity, if any.</summary>
    private sealed class SpyPlan(
        ValidationSeverity? severity = null,
        string toteDefault = "greenmade-27",
        bool withBoxes = false,
        IReadOnlyList<string>? stockIds = null,
        bool nullMessage = false) : IPlanGenerator
    {
        public const string Id = "spy-plan";

        public int ValidateCalls { get; private set; }
        public int GenerateCalls { get; private set; }
        public ReferenceValues? ValidatedWith { get; private set; }
        public ReferenceValues? GeneratedWith { get; private set; }
        public PlanResult Generated { get; } = new();

        public PlanIdentity Identity { get; } = new()
        {
            Id = Id, Version = 1, Name = "Spy", Status = PlanStatus.Live, Access = PlanAccess.Free, Build = PlanBuild.BuiltAndTested, Category = "Test", Summary = "Test plan.", Position = 1,
            Area = PlanArea.Workshop, Skill = PlanSkill.Beginner, Time = "One day",
        };

        public InputSchema Schema { get; } = new(
        [
            new CatalogRefInput { Key = "tote", Label = "Tote", Group = "g", Order = 1, Catalog = "totes", AllowCustom = true, Default = toteDefault },
            .. withBoxes
                ? new InputDefinition[]
                {
                    new RepeatingGroupInput
                    {
                        Key = "boxes", Label = "Boxes", Group = "g", Order = 2, MaxItems = 3, DefaultItems = 1,
                        Items =
                        [
                            new BoolInput { Key = "lidded", Label = "Lidded", Group = "g", Order = 1, Default = true },
                            new CatalogRefInput
                            {
                                Key = "boxTote", Label = "Box tote", Group = "g", Order = 2, Catalog = "totes", Default = "greenmade-27",
                                VisibleWhen = new VisibleWhen("lidded", "true"),
                            },
                        ],
                    },
                }
                : [],
        ]);

        public IReadOnlyList<string> StockIds { get; } = stockIds ?? [];

        public IReadOnlyList<ValidationMessage> Validate(NormalizedInputs inputs, ReferenceValues reference)
        {
            ValidateCalls++;
            ValidatedWith = reference;
            if (nullMessage)
                return [null!];
            return severity is { } s ? [new() { Severity = s, Code = "SPY", Message = "spy" }] : [];
        }

        public PlanResult Generate(NormalizedInputs inputs, ReferenceValues reference)
        {
            GenerateCalls++;
            GeneratedWith = reference;
            return Generated;
        }
    }
}
