namespace Plans.Core.Engine;

/// <summary>Which side a <see cref="PlanView"/> looks at the build from (DR-D3). Up is always up.</summary>
public enum ViewDirection
{
    /// <summary>From the room side; screen right is the plan's +X.</summary>
    Front,

    /// <summary>From the wall side; screen right is -X.</summary>
    Back,

    /// <summary>From the build's left-hand side; screen right is +Z.</summary>
    Left,

    /// <summary>From the build's right-hand side; screen right is -Z, so the room side is on the left.</summary>
    Right,
}

/// <summary>
/// A flat view a plan can be drawn in (CR-15), e.g. "Front elevation". The plan says which sides
/// of its build are worth drawing and which of its numbers belong on the drawing; pages draw any
/// plan from this without plan-specific code.
/// </summary>
public sealed record PlanView
{
    /// <summary>The most views one plan may declare.</summary>
    public const int MaxPerPlan = 4;

    /// <summary>The longest <see cref="Id"/>.</summary>
    public const int MaxIdLength = 24;

    /// <summary>The longest <see cref="Title"/>.</summary>
    public const int MaxTitleLength = 40;

    /// <summary>Lower-case letters, digits and hyphens, starting with a letter, 1 to <see cref="MaxIdLength"/> characters, unique within the plan. What other things point at; never shown.</summary>
    public required string Id { get; init; }

    /// <summary>The name shown with the figure, 1 to <see cref="MaxTitleLength"/> characters.</summary>
    public required string Title { get; init; }

    public required ViewDirection Direction { get; init; }

    /// <summary>Whether the reference parts (the totes) are drawn too.</summary>
    public required bool ShowReference { get; init; }

    /// <summary>Lengths from the floor to write down the side of the drawing; null for none.</summary>
    public ViewHeightMarks? HeightMarks { get; init; }
}

/// <summary>
/// Where a view's height marks come from: the key of a <b>table</b> summary value and the header
/// of its column of lengths (for example <c>railHeights</c> and <c>Rail top</c>).
/// </summary>
public sealed record ViewHeightMarks(string Table, string Column);
