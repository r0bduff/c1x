namespace Plans.Core.Engine;

public enum ToolNeed { Required, Helpful }

public sealed record PlanTool(string Name, string Use, ToolNeed Needed, string? Cheaper = null);

public sealed record FinishingNote(string Title, string Text);

public sealed record PlanQuestion(string Question, string Answer)
{
    public const int MaxPerPlan = 8;
}
