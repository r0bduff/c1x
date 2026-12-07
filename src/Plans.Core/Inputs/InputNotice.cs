namespace Plans.Core.Inputs;

/// <summary>Why the normalizer used something other than what was sent.</summary>
public enum InputNoticeKind
{
    /// <summary>A number was moved to the nearest step.</summary>
    Snapped,
    /// <summary>A number, or a group's item count, was moved into its allowed range.</summary>
    Clamped,
    /// <summary>The value couldn't be read (not a number, not an option, not a catalog id), so the default was used.</summary>
    Invalid,
    /// <summary>The key isn't an input of this plan, so it was ignored.</summary>
    Ignored,
}

/// <summary>
/// Tells the user a value was changed, ignored or replaced: inputs are never silently altered
/// (PE-D4). <see cref="InputKey"/> is the input's key, or <c>group[i].field</c> for a group item's
/// field (i 0-based). <see cref="RawValue"/> is what was sent; <see cref="UsedValue"/> is what was
/// used, written as in the canonical form (null when nothing is used: ignored, or an optional
/// number left unset).
/// </summary>
public sealed record InputNotice(
    string InputKey,
    InputNoticeKind Kind,
    string Message,
    string? RawValue,
    string? UsedValue);
