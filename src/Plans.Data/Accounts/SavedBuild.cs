namespace Plans.Data.Accounts;

/// <summary>The stored sizing and progress that can travel with a builder (PA-D18, PA-D20).</summary>
public sealed class SavedBuild
{
    public const string EmptyProgress = """{"have":[],"done":[],"last":0}""";

    public required string Id { get; set; }
    public long PersonId { get; set; }
    public long? DeviceId { get; set; }
    public required string PlanId { get; set; }
    public int Version { get; set; }
    public required string Query { get; set; }
    public required byte[] QueryHash { get; set; }
    public string Progress { get; set; } = EmptyProgress;

    /// <summary>Goes up each time the build changes size, so older ticks are refused even when it is back at their size (DF-010 Req 5).</summary>
    public int Revision { get; set; }

    /// <summary>An older second build of one plan, kept but never shown (DF-010 Req 9); the model's query filter leaves it out.</summary>
    public bool Hidden { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
