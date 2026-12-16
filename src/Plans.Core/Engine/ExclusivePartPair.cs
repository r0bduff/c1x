namespace Plans.Core.Engine;

/// <summary>Two part numbers that can't both be in one build, so they may share a letter (CR-22 Req 4).</summary>
public sealed record ExclusivePartPair(string A, string B);
