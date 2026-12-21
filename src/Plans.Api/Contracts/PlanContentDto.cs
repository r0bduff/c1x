using System.Text.Json.Serialization;
using Plans.Core.Engine;

namespace Plans.Api.Contracts;

public sealed record PlanToolDto(string Name, string Use, ToolNeed Needed)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Cheaper { get; init; }
}

public sealed record FinishingNoteDto(string Title, string Text);

public sealed record PlanQuestionDto(string Question, string Answer);

public sealed record GlanceFactDto(string Key, string Value)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Note { get; init; }
}

public sealed record AssemblyNoteDto(IReadOnlyList<string> Letters, string Text);
