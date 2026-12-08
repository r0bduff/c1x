using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;

namespace Plans.Core.Tests.Engine;

/// <summary>
/// CR-10 Req 3: configures every showcase preset of every plan given and describes each one that
/// isn't exact: an error message, an input notice (warnings are allowed), a value the build drops
/// (hidden by another input) or a value not written the way the canonical inputs write it
/// (<c>24.0</c> for <c>24</c>). An empty list means every preset is good. Public, because the
/// test over the app's registered plans lives in <c>Plans.Data.Tests</c>, where the seeded
/// reference data is.
/// </summary>
public static class ShowcaseCheck
{
    public static IReadOnlyList<string> Problems(IEnumerable<IPlanGenerator> plans, IReferenceDataProvider referenceData)
    {
        var registered = plans.ToList();
        var engine = new PlanEngine(new PlanCatalog(registered), referenceData);
        var problems = new List<string>();

        // Every version, not just the latest: old versions stay registered.
        foreach (var plan in registered)
            foreach (var preset in plan.Showcase)
            {
                var result = engine.Configure(plan.Identity.Id, plan.Identity.Version, new RawInputs { Values = preset.Inputs });
                var found = result.Outcome == ConfigureOutcome.NotFound
                    ? ["the plan wasn't found"]
                    : result.Validation
                        .Where(message => message.Severity == ValidationSeverity.Error)
                        .Select(message => $"error {message.Code}: {message.Message}")
                        .Concat(result.Notices.Select(notice => $"notice on \"{notice.InputKey}\": {notice.Message}"))
                        .Concat(InexactValues(preset, result));
                problems.AddRange(found.Select(problem => $"{plan.Identity} preset \"{preset.Name}\": {problem}"));
            }

        return problems;
    }

    // The normalizer drops a hidden input and tidies a value's text without a notice, so the
    // showcase would serve inputs that differ from the build. Compare against the canonical set.
    private static IEnumerable<string> InexactValues(ShowcasePreset preset, ConfigureResult result)
    {
        foreach (var (key, value) in preset.Inputs)
        {
            if (!result.Inputs.TryGetValue(key, out var canonical))
                yield return $"\"{key}\" is hidden by another input, so the build ignores it.";
            else if (!string.Equals(value, canonical, StringComparison.Ordinal))
                yield return $"\"{key}\" is \"{value}\"; write it \"{canonical}\".";
        }
    }
}
