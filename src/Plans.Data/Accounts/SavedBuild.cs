namespace Plans.Data.Accounts;

/// <summary>The stored sizing and progress that can travel with a builder (PA-D18, PA-D20).</summary>
public sealed class SavedBuild
{
    public required string Id { get; set; }
    public long PersonId { get; set; }
    public long? DeviceId { get; set; }
    public required string PlanId { get; set; }
    public int Version { get; set; }
    public required string Query { get; set; }
    public required byte[] QueryHash { get; set; }
    public string Progress { get; set; } = """{"have":[],"done":[],"last":0}""";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
