namespace Plans.Core.Inputs;

/// <summary>What is wrong with a plan's input declaration (ST-04 Req 2).</summary>
public enum SchemaProblemKind
{
    /// <summary>Two inputs (or two fields of one group's items) share a key.</summary>
    DuplicateKey,
    /// <summary>A key that isn't camelCase (letters and digits, starting with a lowercase letter).</summary>
    InvalidKey,
    /// <summary><c>VisibleWhen</c> names a key that isn't declared.</summary>
    VisibleWhenMissingKey,
    /// <summary><c>VisibleWhen</c> asks for a value the named input can never have.</summary>
    VisibleWhenImpossibleValue,
    /// <summary>
    /// <c>VisibleWhen</c> names a Number or RepeatingGroup input: it may only depend on a Choice,
    /// Bool or CatalogRef (proposed CR-D from the ST-01 paper test, pending Gate PE-G1).
    /// </summary>
    VisibleWhenUnsupportedType,
    /// <summary><c>VisibleWhen</c> names an input that doesn't come earlier in <c>Order</c> (itself included).</summary>
    VisibleWhenNotEarlier,
    /// <summary>A number's <c>Default</c> or <c>Max</c> isn't <c>Min + k × Step</c>.</summary>
    OffStepGrid,
    /// <summary>A number's <c>Min</c> is greater than its <c>Max</c>.</summary>
    MinGreaterThanMax,
    /// <summary>A number's default is outside [Min, Max], or a group's <c>DefaultItems</c> outside [MinItems, MaxItems].</summary>
    DefaultOutOfRange,
    /// <summary>A choice's default isn't one of its option values.</summary>
    ChoiceDefaultNotAnOption,
    /// <summary>A group's <c>MinItems</c> is greater than its <c>MaxItems</c>.</summary>
    MinItemsGreaterThanMaxItems,
    /// <summary>
    /// Anything else that would make the input unusable: step ≤ 0, a required number with no
    /// default, a count that isn't whole, a range too large for decimal arithmetic, a choice
    /// with no, empty or duplicate option values, a catalog ref defaulting to <c>custom</c> without
    /// <c>AllowCustom</c>, a group with no items or a nested group.
    /// </summary>
    InvalidDefinition,
}

/// <summary>
/// One problem in a schema. <see cref="InputKey"/> is the input's key, or <c>group[].field</c>
/// for a field of a group's items.
/// </summary>
public sealed record SchemaProblem(string InputKey, SchemaProblemKind Kind, string Message);
