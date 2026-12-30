using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;
using Plans.Core.Shopping;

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

    /// <summary>As <see cref="FewestSheets"/>, and use up as little of a sheet's length as possible when every part can be cut across it (CR-04).</summary>
    bool CrosscutSheetsFirst => false;

    /// <summary>Lay this plan's sheet stocks out on as few sheets as possible, reusing what is left beside a part (PE-D41).</summary>
    bool FewestSheets => false;

    /// <summary>Every fixed tool id the plan may place or use for measurements.</summary>
    IReadOnlyList<string> ToolIds => [];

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
    /// Which letter each part number gets (CR-22): the letter a builder pencils on that part, the
    /// same at every size. Declared in the order the builder first cuts them, so A is the first
    /// part made. Empty (the default) = the plan's parts carry no letters yet.
    /// </summary>
    /// <remarks>Declare it on the class that lists <see cref="IPlanGenerator"/>, as for <see cref="Showcase"/>.</remarks>
    IReadOnlyDictionary<string, string> PartLetters => new Dictionary<string, string>();

    /// <summary>
    /// Pairs of part numbers that never appear in the same build (say, a ripped rail and a
    /// whole-board rail, picked by an option). Only these may share a letter (CR-22 Req 4).
    /// </summary>
    IReadOnlyList<ExclusivePartPair> ExclusivePartNumbers => [];

    /// <summary>
    /// What the shopping list says about this plan (CR-25): its reference group's title and note, and what each
    /// stock or hardware code is for. The default is generic wording and no uses.
    /// </summary>
    /// <remarks>Declare it on the class that lists <see cref="IPlanGenerator"/>, as for <see cref="Showcase"/>.</remarks>
    ShoppingText Shopping => ShoppingText.Default;

    // Optional CR-27 copy for the plan detail. Configure copy belongs to PlanResult.
    string? ShortName => null;
    IReadOnlyList<PlanTool> Tools => [];
    IReadOnlyList<FinishingNote> Finishing => [];
    IReadOnlyList<PlanQuestion> Questions => [];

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
