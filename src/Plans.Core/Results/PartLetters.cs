using System.Text.RegularExpressions;

namespace Plans.Core.Results;

/// <summary>
/// Part letters (CR-22): the one or two capital letters a builder pencils on a cut part. A to Z
/// without I and O (they read as 1 and 0), then AA, AB, … from the same 24 letters.
/// </summary>
public static partial class PartLetters
{
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ";

    /// <summary>The letter for the <paramref name="index"/>th distinct part a plan needs, counting from 0: A, B, … Z, AA, AB, …</summary>
    public static string At(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        // shortcut: two letters only (576 parts more than 24), upgrade if a plan ever needs 600 distinct parts.
        if (index < Alphabet.Length)
            return Alphabet[index].ToString();
        var rest = index - Alphabet.Length;
        if (rest >= Alphabet.Length * Alphabet.Length)
            throw new ArgumentOutOfRangeException(nameof(index), index, "A plan can have at most 600 lettered parts.");
        return $"{Alphabet[rest / Alphabet.Length]}{Alphabet[rest % Alphabet.Length]}";
    }

    /// <summary>One or two capital letters from A to Z, neither of them I or O.</summary>
    public static bool IsValid(string? letter) => letter is not null && ShapeRegex().IsMatch(letter);

    [GeneratedRegex("^[A-HJ-NP-Z]{1,2}$")]
    private static partial Regex ShapeRegex();
}
