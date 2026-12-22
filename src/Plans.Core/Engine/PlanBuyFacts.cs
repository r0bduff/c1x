namespace Plans.Core.Engine;

/// <summary>Figures read from the plan's default build.</summary>
public enum PlanIncludeCount
{
    Steps,

    /// <summary>The parts you cut; totes, tools and other reference parts don't count.</summary>
    Parts,
}

/// <summary>A figure and its caption in the buy panel.</summary>
public sealed record PlanInclude
{
    public PlanInclude(string figure, string text) => (Figure, Text) = (figure, text);

    public PlanInclude(PlanIncludeCount count, string text) => (Count, Text) = (count, text);

    public string Text { get; }
    public string? Figure { get; }
    public PlanIncludeCount? Count { get; }
}

/// <summary>Things to check before buying a plan.</summary>
public sealed record PlanCaution(string Title, IReadOnlyList<string> Items)
{
    public const int MaxItems = 5;
}
