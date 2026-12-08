using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;

namespace Plans.Core.Tests.Engine;

/// <summary>
/// CR-10 Req 3: configures every showcase preset of every plan given and describes each one that
/// isn't exact: an error message or an input notice (warnings are allowed). An empty list means
/// every preset is good. Public, because the test over the app's registered plans lives in
/// <c>Plans.Data.Tests</c>, where the seeded reference data is.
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
                var found = result.Validation
                    .Where(message => message.Severity == ValidationSeverity.Error)
                    .Select(message => $"error {message.Code}: {message.Message}")
                    .Concat(result.Notices.Select(notice => $"notice on \"{notice.InputKey}\": {notice.Message}"));
                problems.AddRange(found.Select(problem => $"{plan.Identity} preset \"{preset.Name}\": {problem}"));
            }

        return problems;
    }
}
