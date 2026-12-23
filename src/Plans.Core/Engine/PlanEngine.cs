using Plans.Core.Inputs;
using Plans.Core.Layout;
using Plans.Core.Reference;
using Plans.Core.Results;
using Plans.Core.Shopping;

namespace Plans.Core.Engine;

/// <summary>
/// The configure pipeline (ST-05 Req 5): runs every plan the same way, so a plan only writes its
/// own checks and its own parts. Stateless and stores nothing (CLAUDE.md §4.6); the same plan
/// version, raw inputs and reference data always give the same answer.
/// </summary>
/// <remarks>
/// Bad user input never throws: it becomes notices (ST-04) or validation messages (PE-D14).
/// Only bugs throw: a plan whose default tote or declared stock is missing from the reference
/// data, or a plan that breaks its own contract.
/// </remarks>
public sealed class PlanEngine
{
    private readonly IPlanCatalog _catalog;
    private readonly IReferenceDataProvider _referenceData;

    public PlanEngine(IPlanCatalog catalog, IReferenceDataProvider referenceData)
    {
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _referenceData = referenceData ?? throw new ArgumentNullException(nameof(referenceData));
    }

    /// <summary>The pipeline with the raw values and groups passed separately, as ST-05 Req 5 writes it.</summary>
    public ConfigureResult Configure(string planId, int? version, IReadOnlyDictionary<string, string> rawInputs,
        IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string>>>? rawGroups)
    {
        ArgumentNullException.ThrowIfNull(rawInputs);
        return Configure(planId, version, rawGroups is null
            ? new RawInputs { Values = rawInputs }
            : new RawInputs { Values = rawInputs, Groups = rawGroups });
    }

    /// <summary>
    /// Configures plan <paramref name="planId"/> at <paramref name="version"/> (the latest when
    /// null) from the inputs exactly as the browser sent them.
    /// </summary>
    /// <remarks>
    /// The paid check (EP-Paid-Plans/ST-01, PA-D1): unless <paramref name="owned"/>, a paid plan answers with the
    /// locked preview. Leaving it out is safe: nothing gets a paid plan's cut sizes by forgetting to ask.
    /// </remarks>
    /// <returns>
    /// <see cref="ConfigureOutcome.NotFound"/> for an unknown plan or version;
    /// <see cref="ConfigureOutcome.Invalid"/> when the plan's validation found an error (no result);
    /// otherwise <see cref="ConfigureOutcome.Ok"/> with the result.
    /// </returns>
    /// <exception cref="InvalidOperationException">The reference data lacks the plan's default tote or a declared stock (a deployment bug).</exception>
    public ConfigureResult Configure(string planId, int? version, RawInputs raw, bool owned = false)
    {
        ArgumentNullException.ThrowIfNull(planId);
        ArgumentNullException.ThrowIfNull(raw);

        // 1. Resolve the plan version.
        var plan = version is { } v ? _catalog.Get(planId, v) : _catalog.Get(planId);
        if (plan is null)
            return ConfigureResult.NotFound();

        // 2. The ids each referenced catalog offers today: active rows (plus the plan's own
        //    defaults). A retired tote can't be picked any more, so the normalizer swaps it for
        //    the default with a notice (AC9).
        var options = CatalogOptionsFor(plan);

        // 3. Clean the inputs (ST-04).
        var (inputs, notices) = InputNormalizer.Normalize(plan.Schema, raw, options);
        var canonical = inputs.ToCanonical();
        var inputText = inputs.ToInchText();
        bool? locked = plan.Identity.Access == PlanAccess.Paid ? !owned : null;

        // 4. Look up the specs the plan will use: the snapshot (PE-D12).
        var reference = ResolveReference(plan, canonical);

        // 5. Validate: any error stops here, with everything but the result (PE-D14). Only Error
        //    blocks; warnings and passes never do (CR-16 Req 4).
        var checks = plan.Validate(inputs, reference)
            ?? throw new InvalidOperationException($"{plan.Identity}: Validate returned null; return an empty list instead.");
        if (checks.Any(m => m is null))
            throw new InvalidOperationException($"{plan.Identity}: Validate returned a null message.");
        if (checks.Any(m => m.Severity == ValidationSeverity.Error))
            return ConfigureResult.Invalid(plan.Identity, canonical, notices, checks, reference) with { InputText = inputText, Locked = locked };

        // 6. Generate.
        var result = plan.Generate(inputs, reference)
            ?? throw new InvalidOperationException($"{plan.Identity}: Generate returned null.");
        result = WithLetters(plan, result);
        var layout = BoardLayouter.Build(result.Parts, reference, plan.CrosscutSheetsFirst);
        var shopping = ShoppingListBuilder.Build(plan.Identity.Id, plan.Shopping, layout, result, reference, _referenceData);
        var extent = result.Extent;
        if (locked == true)
        {
            // What to buy stays; how to cut it doesn't.
            result = LockedPreview.Of(result);
            layout = layout with { Stocks = [], Sheets = [] };
        }

        return ConfigureResult.Ok(plan.Identity, canonical, notices, checks, reference, result) with
        {
            InputText = inputText,
            Layout = layout,
            Shopping = shopping,
            Extent = extent,
            Locked = locked,
        };
    }

    /// <summary>
    /// Gives every cut part the letter its plan declared for its part number (CR-22); every other
    /// part gets none, overwriting any letter the plan set itself.
    /// </summary>
    private static PlanResult WithLetters(IPlanGenerator plan, PlanResult result)
    {
        var letters = plan.PartLetters;
        string? LetterOf(Part p) => p.Role == PartRole.Cut && letters.TryGetValue(p.PartNumber, out var letter) ? letter : null;
        // A layout piece (CR-40) carries the letter of the cut piece it stands for, found by part number.
        string? LayoutLetterOf(Part p) => letters.TryGetValue(p.PartNumber, out var letter) ? letter : p.Letter;
        if (result.Parts.All(p => p.Letter == LetterOf(p))
            && result.Steps.All(s => s.Layout?.All(p => p.Letter == LayoutLetterOf(p)) != false))
            return result;   // nothing to change: hand back the plan's own result
        return result with
        {
            Parts = [.. result.Parts.Select(p => p with { Letter = LetterOf(p) })],
            Steps = [.. result.Steps.Select(s => s.Layout is null ? s
                : s with { Layout = [.. s.Layout.Select(p => p with { Letter = LayoutLetterOf(p) })] })],
        };
    }

    /// <summary>
    /// The ids a user may send for each catalog: the active totes, plus this plan's own default
    /// tote ids. A default stays acceptable after it is retired, because the canonical inputs (and
    /// so every shared URL) carry it; without this, reloading such a URL would always report
    /// "X isn't available, so X was used".
    /// </summary>
    private CatalogOptions CatalogOptionsFor(IPlanGenerator plan)
    {
        var refs = PlanCatalog.CatalogRefs(plan.Schema).ToList();

        // PlanCatalog refuses these at startup; checked again for any other IPlanCatalog.
        foreach (var (key, catalogRef) in refs)
            if (!ReferenceCatalogs.IsSupported(catalogRef.Catalog))
                throw new InvalidOperationException($"{plan.Identity}: {PlanCatalog.UnsupportedCatalog(key, catalogRef.Catalog)}");

        if (refs.Count == 0)
            return CatalogOptions.Empty;

        var toteIds = _referenceData.ActiveTotes().Select(t => t.Id)
            .Concat(refs.Select(r => r.Input.Default))
            .ToList();
        return new CatalogOptions(new Dictionary<string, IEnumerable<string>> { [ReferenceCatalogs.Totes] = toteIds });
    }

    /// <summary>
    /// The tote behind every visible catalog ref that isn't <c>custom</c>, and every declared stock.
    /// Visible values are read from the canonical form, which already leaves hidden inputs out and
    /// names group fields <c>group[i].field</c>, the same keys the notices use.
    /// </summary>
    private ReferenceValues ResolveReference(IPlanGenerator plan, IReadOnlyDictionary<string, string> canonical)
    {
        var totes = new List<KeyValuePair<string, ToteSpec>>();

        foreach (var input in plan.Schema.Inputs)
        {
            if (input is CatalogRefInput)
                AddTote(input.Key);
            else if (input is RepeatingGroupInput group)
                for (var i = 0; i < group.MaxItems; i++)
                    foreach (var field in group.Items.OfType<CatalogRefInput>())
                        AddTote($"{group.Key}[{i}].{field.Key}");
        }

        var stock = plan.StockIds.Select(id => KeyValuePair.Create(id,
            _referenceData.StockById(id)
            ?? throw new InvalidOperationException($"{plan.Identity}: declared stock \"{id}\" isn't in the reference data.")));

        var tools = plan.ToolIds.Distinct(StringComparer.Ordinal).Select(id => KeyValuePair.Create(id,
            _referenceData.ToolById(id)
            ?? throw new InvalidOperationException($"{plan.Identity}: declared tool '{id}' isn't in the reference data.")));

        return new ReferenceValues(totes, stock.DistinctBy(pair => pair.Key, StringComparer.Ordinal), tools);

        void AddTote(string key)
        {
            if (!canonical.TryGetValue(key, out var id) || id == CatalogRefInput.Custom)
                return;   // hidden, or the user enters the sizes
            // By id, retired included: the plan's default may have been retired since (PE-D12).
            var tote = _referenceData.ToteById(id)
                ?? throw new InvalidOperationException($"{plan.Identity}: tote \"{id}\" (input \"{key}\") isn't in the reference data.");
            totes.Add(KeyValuePair.Create(key, tote));
        }
    }
}
