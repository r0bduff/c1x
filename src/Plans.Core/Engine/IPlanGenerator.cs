using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;

namespace Plans.Core.Engine;

/// <summary>
/// The one seam every plan plugs into (ST-05 Req 2, design doc §5.1, PE-D2). A plan is a C#
/// class: it declares who it is, what inputs it takes and what stock it uses, then writes only
/// its own checks and its own parts. Everything else (cleaning inputs, looking up reference
/// data, deciding whether to generate) is done the same way for every plan by
/// <see cref="PlanEngine"/>.
/// </summary>
public interface IPlanGenerator
{
    PlanIdentity Identity { get; }

    /// <summary>The inputs this plan accepts (ST-04). Must pass <see cref="InputSchema.Check"/>, or registration fails.</summary>
    InputSchema Schema { get; }

    /// <summary>
    /// Every stock id the plan may use (e.g. <c>2x4</c>). Their specs are resolved on every
    /// configure call and handed over in <see cref="ReferenceValues.Stock"/>.
    /// </summary>
    IReadOnlyList<string> StockIds { get; }

    /// <summary>
    /// Optional example builds, in the order to show them (CR-10): at most
    /// <see cref="ShowcasePreset.MaxPerPlan"/>. A plan that declares none needn't mention this.
    /// </summary>
    /// <remarks>
    /// Declare it on the class that lists <see cref="IPlanGenerator"/>. A property added only on a
    /// subclass doesn't replace this default (a C# rule for default interface members).
    /// </remarks>
    IReadOnlyList<ShowcasePreset> Showcase => [];

    /// <summary>
    /// Optional sizes to start from on the plan page, in the order to show them (CR-26). A plan that
    /// declares none needn't mention this.
    /// </summary>
    /// <remarks>Declare it on the class that lists <see cref="IPlanGenerator"/>, as for <see cref="Showcase"/>.</remarks>
    IReadOnlyList<CommonSize> CommonSizes => [];

    /// <summary>
    /// Optional flat views the plan can be drawn in, in the order to show them (CR-15): at most
    /// <see cref="PlanView.MaxPerPlan"/>. A plan that declares none needn't mention this.
    /// </summary>
    /// <remarks>Declare it on the class that lists <see cref="IPlanGenerator"/>, as for <see cref="Showcase"/>.</remarks>
    IReadOnlyList<PlanView> Views => [];

    /// <summary>
    /// The plan's own checks, as data (PE-D14): never throw for bad input. Every check, in the
    /// order to show them, passes included (CR-16 Req 2). Any <see cref="ValidationSeverity.Error"/>
    /// stops <see cref="Generate"/> from being called; warnings and passes are returned alongside
    /// the result. A plan that makes no checks returns an empty list.
    /// </summary>
    IReadOnlyList<ValidationMessage> Validate(NormalizedInputs inputs, ReferenceValues reference);

    /// <summary>
    /// Builds the result. Called only when <see cref="Validate"/> returned no errors, so it may
    /// assume the inputs are buildable. Must be deterministic: the same inputs and reference
    /// values always give the same result (design doc §5.7).
    /// </summary>
    PlanResult Generate(NormalizedInputs inputs, ReferenceValues reference);
}
