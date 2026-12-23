using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;

namespace Plans.Core.Tests.Engine;

/// <summary>
/// CR-15 Req 3: configures every plan given with no inputs and describes each view whose height
/// marks don't point at a table of lengths: a missing key, a single value, a missing column, or
/// a cell that isn't a number in inches. An empty list means every view is usable. Public,
/// because the test over the app's registered plans lives in <c>Plans.Data.Tests</c>, where the
/// seeded reference data is.
/// </summary>
public static class ViewCheck
{
    public static IReadOnlyList<string> Problems(IEnumerable<IPlanGenerator> plans, IReferenceDataProvider referenceData)
    {
        var registered = plans.ToList();
        var engine = new PlanEngine(new PlanCatalog(registered, showUnreleased: true), referenceData);
        var problems = new List<string>();

        // Every version, not just the latest: old versions stay registered.
        foreach (var plan in registered.Where(p => p.Views.Any(v => v.HeightMarks is not null)))
        {
            ConfigureResult result;
            try
            {
                result = engine.Configure(plan.Identity.Id, plan.Identity.Version, RawInputs.Empty);
            }
            catch (InvalidOperationException exception)
            {
                problems.Add($"{plan.Identity}: configure threw: {exception.Message}");
                continue;
            }

            foreach (var view in plan.Views.Where(v => v.HeightMarks is not null))
                problems.AddRange(Check(result, view.HeightMarks!)
                    .Select(problem => $"{plan.Identity} view \"{view.Id}\": {problem}"));
        }

        return problems;
    }

    private static IEnumerable<string> Check(ConfigureResult result, ViewHeightMarks marks)
    {
        if (result.Result is null)
            return ["the plan with no inputs doesn't configure, so the height marks can't be checked"];

        var summary = result.Result.Summary.FirstOrDefault(value => value.Key == marks.Table);
        if (summary is null)
            return [$"height marks ask for \"{marks.Table}\", which isn't in the summary"];
        if (summary is not TableSummaryValue table)
            return [$"height marks ask for \"{marks.Table}\", which is a single value, not a table"];

        var column = table.Columns.ToList().IndexOf(marks.Column);
        if (column < 0)
            return [$"table \"{marks.Table}\" has no column \"{marks.Column}\""];

        return table.Rows
            .Select((row, i) => (Row: i + 1, Cell: row[column]))
            .Where(r => r.Cell is not NumberCell { Unit: SummaryUnit.Inches })
            .Select(r => $"row {r.Row} of column \"{marks.Column}\" in \"{marks.Table}\" isn't a number in inches");
    }
}
