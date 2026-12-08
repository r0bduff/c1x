using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;
using Plans.Core.Rules;
using Plans.Core.Units;
using Keys = Plans.Core.Plans.ToteWall.ToteWallInputs.Keys;

namespace Plans.Core.Plans.ToteWall;

/// <summary>The tote wall's own validation codes. Stable once released, like the shared ones (<see cref="RuleCodes"/>).</summary>
public static class ToteWallCodes
{
    /// <summary>A custom tote whose lip is not below its overall height. An error (TW-D14 rule 1).</summary>
    public const string ToteLipInvalid = "TOTE_LIP_INVALID";

    /// <summary>The rack is wider than the longest board the stringers come in. An error (TW-D14 rule 2).</summary>
    public const string StringerTooLong = "STRINGER_TOO_LONG";
}

/// <summary>
/// <c>tote-wall@1</c>: a free-standing 2x4 rack for 27-gallon totes that slide in on ripped
/// rails (EP-Tote-Wall). ST-01 gave it its identity, inputs and safety checks; ST-02 builds its
/// parts, hardware, steps and summary (see <see cref="ToteWallGenerator"/>).
/// </summary>
public sealed class ToteWallV1 : IPlanGenerator
{
    public const string Id = "tote-wall";

    /// <summary>The kiln-dried 2x4 stock: stringers, uprights, rails and braces.</summary>
    public const string StudStock = "2x4";

    /// <summary>The pressure-treated 2x4 stock, used for the bottom stringers when asked for.</summary>
    public const string TreatedStock = "2x4-treated";

    /// <summary>A top rail above this is awkward to lift totes down from (TW-D14 rule 4).</summary>
    public const decimal ReachLimit = 72m;

    /// <summary>Taller than this many times its depth, an unanchored rack can tip (TW-D14 rule 5).</summary>
    public const decimal MaxTipRatio = 3m;

    public PlanIdentity Identity { get; } = new()
    {
        Id = Id, Version = 1, Name = "Tote Wall", Status = PlanStatus.Live,
        Access = PlanAccess.Free, Category = "Storage",
    };

    public InputSchema Schema { get; } = ToteWallInputs.Schema();

    public IReadOnlyList<string> StockIds { get; } = [StudStock, TreatedStock];

    /// <summary>
    /// The checks, in the order TW-D14 lists them, returning every message that applies. A custom
    /// tote whose lip isn't below its height stops there: the sizes after it would mean nothing.
    /// </summary>
    public IReadOnlyList<ValidationMessage> Validate(NormalizedInputs inputs, ReferenceValues reference)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(reference);

        var tote = ToteWallGeometry.ResolveTote(inputs, reference);
        if (inputs.GetCatalogRef(Keys.Tote) == CatalogRefInput.Custom && tote.LipHeight >= tote.HeightWithLid)
            return [ToteLipInvalid(tote)];

        var geometry = ToteWallGeometry.From(inputs, reference);
        var messages = new List<ValidationMessage>();

        if (geometry.OverallWidth > geometry.LongestStringerBoard)
            messages.Add(StringerTooLong(geometry));

        AddIfAny(messages, SharedRules.CheckCeiling(
            geometry.OverallHeight, inputs.GetNumber(Keys.CeilingHeight), Keys.CeilingHeight));
        AddIfAny(messages, SharedRules.CheckReach(geometry.TopRailTop, ReachLimit, "Top row rail", Keys.Rows));
        // Screwed to the wall, the rack is anchored: the tip-over warning is for free-standing racks only.
        AddIfAny(messages, SharedRules.CheckTipOver(
            geometry.OverallHeight, geometry.FrameDepth, MaxTipRatio, isAnchored: !geometry.FreeStanding, Keys.Rows));

        return messages;
    }

    /// <summary>The parts, hardware, steps and summary for inputs that passed <see cref="Validate"/> (EP-Tote-Wall/ST-02).</summary>
    public PlanResult Generate(NormalizedInputs inputs, ReferenceValues reference)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(reference);
        return ToteWallGenerator.Build(inputs, reference);
    }

    private static void AddIfAny(List<ValidationMessage> messages, ValidationMessage? message)
    {
        if (message is not null)
            messages.Add(message);
    }

    private static ValidationMessage ToteLipInvalid(ToteSpec tote) => new()
    {
        Severity = ValidationSeverity.Error,
        Code = ToteWallCodes.ToteLipInvalid,
        InputKey = Keys.CustomLipHeight,
        Message = $"The lip ({InchFormatter.Format(tote.LipHeight)} up from the bottom) has to be below " +
                  $"the tote's full height ({InchFormatter.Format(tote.HeightWithLid)}). Check your measurements.",
        Values = new Dictionary<string, decimal>
        {
            ["lipHeight"] = tote.LipHeight,
            ["heightWithLid"] = tote.HeightWithLid,
        },
    };

    private static ValidationMessage StringerTooLong(ToteWallGeometry geometry) => new()
    {
        Severity = ValidationSeverity.Error,
        Code = ToteWallCodes.StringerTooLong,
        InputKey = Keys.Bays,
        Message = $"The rack would be {InchFormatter.Format(geometry.OverallWidth)} wide, wider than the longest " +
                  $"board ({FormatBoard(geometry.LongestStringerBoard)}), so build two racks side by side.",
        Values = new Dictionary<string, decimal>
        {
            ["overallWidth"] = geometry.OverallWidth,
            ["longestBoard"] = geometry.LongestStringerBoard,
        },
    };

    /// <summary>"16 ft" for a board sold in whole feet (they all are today), otherwise inches.</summary>
    private static string FormatBoard(decimal inches) =>
        inches % 12 == 0 ? $"{inches / 12} ft" : InchFormatter.Format(inches);
}
