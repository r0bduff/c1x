using System.Runtime.CompilerServices;
using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;

namespace Plans.Core.Engine;

/// <summary>How a configure call ended (ST-05 Req 5).</summary>
public enum ConfigureOutcome
{
    /// <summary>No errors: the result is present (warnings may be too).</summary>
    Ok,

    /// <summary>
    /// At least one validation error: everything except the result is returned, so the form
    /// can show what to fix (PE-D14). Not an exception and not an HTTP error.
    /// </summary>
    Invalid,

    /// <summary>No such plan id, or no such version of it.</summary>
    NotFound,
}

/// <summary>
/// Everything one configure call produced (ST-05 Req 5): who answered, the clean inputs, what
/// was changed on the way in, the validation messages, the reference snapshot and, only when
/// <see cref="Outcome"/> is <see cref="ConfigureOutcome.Ok"/>, the result. Built only through
/// the three factory methods, so those combinations always hold.
/// </summary>
public sealed record ConfigureResult
{
    private static readonly IReadOnlyDictionary<string, string> NoInputs = new Dictionary<string, string>().AsReadOnly();

    private ConfigureResult(
        ConfigureOutcome outcome,
        PlanIdentity? plan,
        IReadOnlyDictionary<string, string> inputs,
        IReadOnlyList<InputNotice> notices,
        IReadOnlyList<ValidationMessage> validation,
        ReferenceValues? reference,
        PlanResult? result)
    {
        Outcome = outcome;
        Plan = plan;
        Inputs = inputs;
        Notices = notices;
        Validation = validation;
        Reference = reference;
        Result = result;
    }

    public ConfigureOutcome Outcome { get; }

    /// <summary>The plan version that answered (the latest when none was asked for); null for NotFound.</summary>
    public PlanIdentity? Plan { get; }

    /// <summary>The canonical inputs (ST-04 Req 6): visible inputs only, keys in ordinal order. Empty for NotFound.</summary>
    public IReadOnlyDictionary<string, string> Inputs { get; }

    /// <summary>What the normalizer changed, ignored or replaced (ST-04), in schema order.</summary>
    public IReadOnlyList<InputNotice> Notices { get; }

    /// <summary>The plan's errors and warnings, as it returned them.</summary>
    public IReadOnlyList<ValidationMessage> Validation { get; }

    /// <summary>The reference snapshot (PE-D12): the specs the plan was given. Null for NotFound.</summary>
    public ReferenceValues? Reference { get; }

    /// <summary>The generated result; present only when <see cref="Outcome"/> is <see cref="ConfigureOutcome.Ok"/>.</summary>
    public PlanResult? Result { get; }

    /// <summary>No such plan or version.</summary>
    public static ConfigureResult NotFound() =>
        new(ConfigureOutcome.NotFound, null, NoInputs, [], [], null, null);

    /// <summary>Validation found at least one error: no result.</summary>
    public static ConfigureResult Invalid(PlanIdentity plan, IReadOnlyDictionary<string, string> inputs,
        IEnumerable<InputNotice> notices, IEnumerable<ValidationMessage> validation, ReferenceValues reference) =>
        new(ConfigureOutcome.Invalid, Required(plan), Required(inputs), Immutable.Copy(notices),
            Immutable.Copy(validation), Required(reference), null);

    /// <summary>No errors: the generated result, with any warnings.</summary>
    public static ConfigureResult Ok(PlanIdentity plan, IReadOnlyDictionary<string, string> inputs,
        IEnumerable<InputNotice> notices, IEnumerable<ValidationMessage> validation, ReferenceValues reference,
        PlanResult result) =>
        new(ConfigureOutcome.Ok, Required(plan), Required(inputs), Immutable.Copy(notices),
            Immutable.Copy(validation), Required(reference), Required(result));

    private static T Required<T>(T value, [CallerArgumentExpression(nameof(value))] string? name = null) where T : class =>
        value ?? throw new ArgumentNullException(name);
}
