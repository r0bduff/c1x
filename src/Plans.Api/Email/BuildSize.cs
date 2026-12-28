using Microsoft.AspNetCore.WebUtilities;
using Plans.Api.Contracts;
using Plans.Core.Inputs;
using Plans.Core.Results;

namespace Plans.Api.Email;

/// <summary>A saved build's address query and the size line its emails show (EP-Paid-Plans/ST-04 Req 4, 5).</summary>
internal static class BuildSize
{
    /// <summary>The query's inputs for this plan, first value of each; anything else in the address is left out.</summary>
    public static Dictionary<string, string> Values(string? query, InputSchema schema) =>
        QueryHelpers.ParseQuery(query)
            .Where(pair => schema.Inputs.Any(input => input.Key == pair.Key) && !string.IsNullOrWhiteSpace(pair.Value[0]))
            .ToDictionary(pair => pair.Key, pair => pair.Value[0]!, StringComparer.Ordinal);

    public static (string Label, string Value)[] Rows(PlanResult result) =>
        [.. result.Summary.OfType<SingleSummaryValue>()
            .Where(s => s.Unit != SummaryUnit.Feet)   // board footage is shopping, not size
            .Select(s => (s.Label, DisplayText.For(s.Value, s.Unit)))];

    public static string Text(PlanResult result) =>
        string.Join(" · ", Rows(result).Select(row => $"{row.Value} {row.Label.ToLowerInvariant()}"));
}
