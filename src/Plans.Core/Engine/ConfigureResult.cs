using System.Runtime.CompilerServices;
using Plans.Core.Inputs;
using Plans.Core.Layout;
using Plans.Core.Reference;
using Plans.Core.Results;
using Plans.Core.Shopping;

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
/// was changed on the way in, the checks and validation messages, the reference snapshot and, only when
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
        IReadOnlyList<ValidationMessage> checks,
        ReferenceValues? reference,
        PlanResult? result)
    {
        Outcome = outcome;
        Plan = plan;
        Inputs = inputs;
        Notices = notices;
        Checks = checks;
        Validation = Immutable.Copy(checks.Where(check => check.Severity != ValidationSeverity.Pass));
        Reference = reference;
        Result = result;
    }

    public ConfigureOutcome Outcome { get; }

    /// <summary>The plan version that answered (the latest when none was asked for); null for NotFound.</summary>
    public PlanIdentity? Plan { get; }

    /// <summary>The canonical inputs (ST-04 Req 6): visible inputs only, keys in ordinal order. Empty for NotFound.</summary>
    public IReadOnlyDictionary<string, string> Inputs { get; }

    /// <summary>
    /// The inch inputs as a tape measure reads them (<c>1 1/2</c>, <see cref="NormalizedInputs.ToInchText"/>), for the
    /// settings boxes (EP-Plan-Page/ST-03.AC3). Empty for NotFound.
    /// </summary>
    public IReadOnlyDictionary<string, string> InputText { get; init; } = NoInputs;

    /// <summary>What the normalizer changed, ignored or replaced (ST-04), in schema order.</summary>
    public IReadOnlyList<InputNotice> Notices { get; }

    /// <summary>Every check the plan made, passes included, in the plan's order (CR-16 Req 2).</summary>
    public IReadOnlyList<ValidationMessage> Checks { get; }

    /// <summary>The plan's errors and warnings: <see cref="Checks"/> without the passes, in the same order.</summary>
    public IReadOnlyList<ValidationMessage> Validation { get; }

    /// <summary>The reference snapshot (PE-D12): the specs the plan was given. Null for NotFound.</summary>
    public ReferenceValues? Reference { get; }

    /// <summary>The generated result; present only when <see cref="Outcome"/> is <see cref="ConfigureOutcome.Ok"/>.</summary>
    public PlanResult? Result { get; }

    /// <summary>The boards to buy and how to cut each (EP-Cut-Optimizer/ST-01); present only when <see cref="Outcome"/> is <see cref="ConfigureOutcome.Ok"/>.</summary>
    public BoardLayout? Layout { get; init; }

    /// <summary>What to buy, with prices and store links (CR-25); present only when <see cref="Outcome"/> is <see cref="ConfigureOutcome.Ok"/>.</summary>
    public ShoppingList? Shopping { get; init; }

    /// <summary>
    /// For a paid plan, whether this is the locked preview's answer (EP-Paid-Plans/ST-01); null for a free plan.
    /// </summary>
    public bool? Locked { get; init; }

    /// <summary>The true overall size, measured before a locked preview rounds the parts. Null without a result.</summary>
    public PlanExtent? Extent { get => field ?? Result?.Extent; init; }

    /// <summary>No such plan or version.</summary>
    public static ConfigureResult NotFound() =>
        new(ConfigureOutcome.NotFound, null, NoInputs, [], [], null, null);

    /// <summary>A check found at least one error: no result. The checks that could be made are still listed (CR-16 Req 5).</summary>
    public static ConfigureResult Invalid(PlanIdentity plan, IReadOnlyDictionary<string, string> inputs,
        IEnumerable<InputNotice> notices, IEnumerable<ValidationMessage> checks, ReferenceValues reference) =>
        new(ConfigureOutcome.Invalid, Required(plan), Required(inputs), Immutable.Copy(notices),
            Immutable.Copy(checks), Required(reference), null);

    /// <summary>No errors: the generated result, with every check.</summary>
    public static ConfigureResult Ok(PlanIdentity plan, IReadOnlyDictionary<string, string> inputs,
        IEnumerable<InputNotice> notices, IEnumerable<ValidationMessage> checks, ReferenceValues reference,
        PlanResult result) =>
        new(ConfigureOutcome.Ok, Required(plan), Required(inputs), Immutable.Copy(notices),
            Immutable.Copy(checks), Required(reference), Required(result));

    private static T Required<T>(T value, [CallerArgumentExpression(nameof(value))] string? name = null) where T : class =>
        value ?? throw new ArgumentNullException(name);
}
