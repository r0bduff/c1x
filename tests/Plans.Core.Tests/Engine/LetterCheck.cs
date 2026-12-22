using Plans.Core.Engine;
using Plans.Core.Results;

namespace Plans.Core.Tests.Engine;

/// <summary>
/// CR-22 Req 7, the shared letter check: every plan's tests call it with the builds they want
/// covered (smallest, largest, every option that adds or drops a part). An empty list means the
/// plan's letters are sound. A plan that declares no letters yet is not checked.
/// </summary>
public static class LetterCheck
{
    public static IReadOnlyList<string> Problems(IPlanGenerator plan, IEnumerable<PlanResult> builds)
    {
        var letters = plan.PartLetters;
        if (letters.Count == 0)
            return [];

        var problems = new List<string>();
        void Add(string message) => problems.Add($"{plan.Identity}: {message}");

        foreach (var (number, letter) in letters)
        {
            if (letter is "I" or "O")
                Add($"letter \"{letter}\" (for {number}) is not allowed: it reads as {(letter == "I" ? "1" : "0")}.");
            else if (!PartLetters.IsValid(letter))
                Add($"letter \"{letter}\" (for {number}) is not one or two capital letters from A to Z.");
        }

        // Two numbers on one letter are fine only when the plan says they can't both appear.
        foreach (var shared in letters.GroupBy(l => l.Value).Where(g => g.Count() > 1))
        {
            var numbers = shared.Select(l => l.Key).Order().ToList();
            for (var i = 0; i < numbers.Count; i++)
                for (var j = i + 1; j < numbers.Count; j++)
                    if (!plan.ExclusivePartNumbers.Any(p => (p.A, p.B) == (numbers[i], numbers[j]) || (p.A, p.B) == (numbers[j], numbers[i])))
                        Add($"{numbers[i]} and {numbers[j]} share letter \"{shared.Key}\" but aren't declared exclusive.");
        }

        var buildNumber = 0;
        foreach (var build in builds)
        {
            buildNumber++;
            foreach (var part in build.Parts)
            {
                // Only cut parts are lettered: not reference, hardware or context ones (CR-30).
                if (part.Role != PartRole.Cut)
                {
                    if (part.Letter is not null)
                        Add($"build {buildNumber}: {part.Role.ToString().ToLowerInvariant()} part {part.PartNumber} has letter \"{part.Letter}\".");
                }
                else if (!letters.TryGetValue(part.PartNumber, out var declared))
                    Add($"build {buildNumber}: part number {part.PartNumber} has no letter.");
                else if (part.Letter != declared)
                    Add($"build {buildNumber}: part number {part.PartNumber} is lettered \"{part.Letter}\", not its declared \"{declared}\".");
            }

            var present = build.Parts.Select(p => p.PartNumber).ToHashSet();
            foreach (var pair in plan.ExclusivePartNumbers.Where(p => present.Contains(p.A) && present.Contains(p.B)))
                Add($"build {buildNumber}: {pair.A} and {pair.B} are declared exclusive but both appear.");
        }

        return problems.Distinct().ToList();
    }
}
