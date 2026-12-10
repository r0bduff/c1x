using Plans.Api.Tests.Infrastructure;
using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;
using Plans.Core.Tests.Engine;

namespace Plans.Api.Tests;

/// <summary>ST-08 Req 6: one <c>AddPlans()</c> registers the catalog and pipeline; the API names no plan.</summary>
public class RegistrationTests
{
    [Fact]
    public void ST08_Req6_ABrokenPlanStopsTheAppAtStartUp()
    {
        // The catalog checks every plan (ST-05 Req 4); building it at start-up means a broken
        // plan fails the deploy rather than a user's first request.
        using var app = new ApiFactory { Plans = [new RenamedPlan("Not_Kebab")] };

        var error = Assert.Throws<InvalidOperationException>(() => app.CreateClient());

        Assert.Contains("Not_Kebab@1", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void CR10_AC3_FivePresetsStopTheAppAtStartUp()
    {
        var presets = Enumerable.Range(1, 5)
            .Select(n => new ShowcasePreset { Name = $"Preset {n}", Inputs = new Dictionary<string, string>() })
            .ToList();
        using var app = new ApiFactory { Plans = [new TestShelfPlan { Showcase = presets }] };

        var error = Assert.Throws<InvalidOperationException>(() => app.CreateClient());

        Assert.Contains("test-shelf@1: Showcase has 5 presets", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ST08_Req6_TheApiDefinesNoPlanOfItsOwn()
    {
        var api = typeof(Plans.Api.Configuration.PlansServiceCollectionExtensions).Assembly;

        var plans = api.GetTypes().Where(t => typeof(IPlanGenerator).IsAssignableFrom(t)).ToList();

        Assert.Empty(plans);
    }

    /// <summary>The test shelf under another id.</summary>
    private sealed class RenamedPlan(string id) : IPlanGenerator
    {
        private readonly TestShelfPlan _inner = new();

        public PlanIdentity Identity => _inner.Identity with { Id = id };
        public InputSchema Schema => _inner.Schema;
        public IReadOnlyList<string> StockIds => _inner.StockIds;
        public IReadOnlyList<ValidationMessage> Validate(NormalizedInputs inputs, ReferenceValues reference) => _inner.Validate(inputs, reference);
        public PlanResult Generate(NormalizedInputs inputs, ReferenceValues reference) => _inner.Generate(inputs, reference);
    }
}
