using Plans.Core.Results;

namespace Plans.Core.Engine;

/// <summary>One assembly step as a plan describes it, before it has a number (EP-Plan-Engine/CR-44).</summary>
public sealed record StepDef(string Phase, string Title, string Caption)
{
    public string Key { get; init; } = "";

    /// <summary>False leaves the step out at this size.</summary>
    public bool When { get; init; } = true;

    public Func<Part, bool>? Adds { get; init; }
    public Func<Part, bool>? WorksOn { get; init; }

    /// <summary>Hardware codes the step names without counting them.</summary>
    public string[] Uses { get; init; } = [];

    /// <summary>Hardware the step counts; a code whose count is 0 is left off the step.</summary>
    public (string Code, int Count)[] Hardware { get; init; } = [];

    public string? Check { get; init; }
    public string? Caution { get; init; }
    public string? Tip { get; init; }
    public bool Anchor { get; init; }
    public int People { get; init; } = 1;
    public Vec3? View { get; init; }
    public string[] Lines { get; init; } = [];
    public StepPicture? Picture { get; init; }
}

/// <summary>Numbers a plan's steps and totals the hardware they count (CR-44).</summary>
public static class StepListBuilder
{
    /// <param name="parts">
    /// The plan's parts. A part with a <see cref="Part.Step"/> (any value) must be added by a step; one without stays so.
    /// Each step lists its part numbers and worked-on parts in this order, and the parts come back in it.
    /// </param>
    /// <param name="defs">Every step in order, including those that don't apply.</param>
    /// <param name="hardware">
    /// The hardware list, in the order shown. Each quantity is what the steps don't count; their counts are added to it,
    /// and an item still at 0 is left out.
    /// </param>
    public static (List<AssemblyStep> Steps, List<Part> Parts, List<HardwareItem> Hardware) Build(
        IReadOnlyList<Part> parts, IEnumerable<StepDef> defs, params HardwareItem[] hardware)
    {
        var steps = new List<AssemblyStep>();
        var stepOf = new Dictionary<string, int>(StringComparer.Ordinal);
        var totals = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var def in defs.Where(d => d.When))
        {
            var number = steps.Count + 1;
            var added = def.Adds is null ? [] : parts.Where(def.Adds).ToList();
            foreach (var part in added)
                stepOf[part.Id] = number;

            var counts = def.Hardware.GroupBy(h => h.Code, h => h.Count).Where(g => g.Sum() > 0)
                .ToDictionary(g => g.Key, g => g.Sum());
            foreach (var (code, count) in counts)
                totals[code] = totals.GetValueOrDefault(code) + count;

            steps.Add(new AssemblyStep
            {
                Number = number,
                TitleKey = def.Key,
                Title = def.Title,
                Phase = def.Phase,
                Caption = def.Caption,
                Check = def.Check,
                Caution = def.Caution,
                Tip = def.Tip,
                Anchor = def.Anchor,
                People = def.People,
                View = def.View,
                Lines = def.Lines,
                Picture = def.Picture,
                PartNumbers = [.. added.Select(p => p.PartNumber).Distinct()],
                WorksOn = def.WorksOn is null ? [] : [.. parts.Where(def.WorksOn).Select(p => p.Id)],
                HardwareCodes = [.. def.Uses, .. counts.Keys],
                HardwareCounts = counts,
            });
        }

        if (totals.Keys.FirstOrDefault(code => !hardware.Any(h => h.Code == code)) is { } unlisted)
            throw new InvalidOperationException($"A step counts '{unlisted}', which is not in the hardware list.");

        List<Part> numbered =
        [
            .. parts.Select(p => p with
            {
                Step = stepOf.TryGetValue(p.Id, out var number) ? number
                    : p.Step is null ? null
                    : throw new InvalidOperationException($"No step adds part '{p.Id}'."),
            }),
        ];

        return (steps, numbered,
        [
            .. hardware.Select(h => h with { Quantity = h.Quantity + totals.GetValueOrDefault(h.Code) })
                .Where(h => h.Quantity > 0),
        ]);
    }
}
