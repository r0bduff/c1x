using System.ComponentModel;
using System.Text.Json.Serialization;
using Plans.Api.Configuration;
using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Layout;
using Plans.Core.Reference;
using Plans.Core.Results;

namespace Plans.Api.Contracts;

/// <summary>The outcome of a configure call that found its plan.</summary>
public enum ConfigureOutcomeDto
{
    /// <summary>No errors: the model is present (warnings may be too).</summary>
    Ok,

    /// <summary>At least one validation error: the model lists are empty (PE-D14).</summary>
    Invalid,
}

/// <summary>
/// Everything one configure call produced (ST-08 Req 3). Returned with 200 for both outcomes:
/// an <c>invalid</c> result is an answer about the inputs, not an HTTP error (PE-D14).
/// </summary>
public sealed record ConfigureResponseDto
{
    /// <summary>The plan version that answered (the latest when none was asked for).</summary>
    public required PlanRefDto Plan { get; init; }

    public required ConfigureOutcomeDto Outcome { get; init; }

    /// <summary>Default direction from the model centre toward the camera.</summary>
    public required Vec3Dto DefaultView { get; init; }

    /// <summary>
    /// The clean inputs in canonical text form (ST-04 Req 6), the same form a URL carries:
    /// visible inputs only, group fields as <c>group[i].field</c>, keys in ordinal order.
    /// </summary>
    public required IReadOnlyDictionary<string, string> Inputs { get; init; }

    /// <summary>
    /// The inch inputs as a tape measure reads them, without the inch mark (<c>"gap": "1 1/2"</c>): what a settings
    /// box shows. Same keys as <see cref="Inputs"/>, inch numbers only; <see cref="Inputs"/> stays what is sent back.
    /// </summary>
    public required IReadOnlyDictionary<string, string> InputText { get; init; }

    /// <summary>What was snapped, clamped, replaced or ignored on the way in.</summary>
    public required IReadOnlyList<InputNoticeDto> Notices { get; init; }

    /// <summary>The plan's errors and warnings: <see cref="Checks"/> without the passes.</summary>
    public required IReadOnlyList<ValidationMessageDto> Validation { get; init; }

    /// <summary>Every check the plan made, passed or not, in the plan's order (CR-16). Listed when <c>invalid</c> too.</summary>
    public required IReadOnlyList<CheckDto> Checks { get; init; }

    /// <summary>The reference specs the plan was given (PE-D12).</summary>
    public required ReferenceSnapshotDto Reference { get; init; }

    /// <summary>Empty when <c>invalid</c>.</summary>
    public required IReadOnlyList<PartDto> Parts { get; init; }

    /// <summary>Empty when <c>invalid</c>.</summary>
    public required IReadOnlyList<HardwareItemDto> Hardware { get; init; }

    /// <summary>Empty when <c>invalid</c>.</summary>
    public required IReadOnlyList<AssemblyStepDto> Steps { get; init; }

    /// <summary>Empty when <c>invalid</c>.</summary>
    public required IReadOnlyList<SummaryValueDto> Summary { get; init; }

    /// <summary>
    /// How big the whole build really is, measured on the finished parts (CR-11). Null when
    /// <c>invalid</c> (there are no parts).
    /// </summary>
    public required ExtentDto? Extent { get; init; }

    /// <summary>
    /// The boards to buy of each stock and how to cut each board (EP-Cut-Optimizer/ST-01). Empty when <c>invalid</c>;
    /// absent from a locked preview.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<StockBoardsDto>? BoardLayout { get; init; }

    /// <summary>One line per stock and length for the whole build (EP-Cut-Optimizer/ST-01 Req 5). Empty when <c>invalid</c>.</summary>
    public required IReadOnlyList<BuyLineDto> BuyList { get; init; }

    /// <summary>The sheets of each sheet stock and the strips to cut from each (EP-Cut-Optimizer/ST-02). Left out when there are no sheet parts, and from a locked preview.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<StockSheetsDto>? SheetLayout { get; init; }

    /// <summary>What to buy, with price guesses in cents and store links (CR-25). Null when <c>invalid</c>.</summary>
    public required ShoppingDto? Shopping { get; init; }

    /// <summary>Hinges for moving parts. Empty when none are declared or the result is invalid.</summary>
    public IReadOnlyList<PivotDto> Pivots { get; init; } = [];

    /// <summary>Slides for moving parts. Empty when none are declared or the result is invalid.</summary>
    public IReadOnlyList<SlideDto> Slides { get; init; } = [];

    /// <summary>Plan-supplied facts for At a glance, which can depend on the configured inputs.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<GlanceFactDto>? Glance { get; init; }

    /// <summary>One sentence per letter or group of letters, in build order.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<AssemblyNoteDto>? Assembly { get; init; }

    /// <summary>
    /// Paid plans only (EP-Paid-Plans/ST-01): true when this device doesn't own the plan, so a model is the locked
    /// preview: part sizes, positions and cuts to the nearest 1/2", no board or sheet layout and no step words.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Locked { get; init; }

    /// <exception cref="ArgumentException">The result is <see cref="ConfigureOutcome.NotFound"/>: that's a 404, with no body to map.</exception>
    public static ConfigureResponseDto From(ConfigureResult result, StoresOptions stores)
    {
        if (result.Outcome == ConfigureOutcome.NotFound || result.Plan is null || result.Reference is null)
            throw new ArgumentException("A NotFound result has no response body; return 404 instead.", nameof(result));

        var model = result.Result;
        var preview = result.Locked == true && model is not null;
        return new()
        {
            Plan = new(result.Plan.Id, result.Plan.Version),
            Outcome = result.Outcome == ConfigureOutcome.Ok ? ConfigureOutcomeDto.Ok : ConfigureOutcomeDto.Invalid,
            DefaultView = Vec3Dto.From(result.Plan.DefaultView),
            Inputs = result.Inputs,
            InputText = result.InputText,
            Notices = [.. result.Notices.Select(InputNoticeDto.From)],
            Validation = [.. result.Validation.Select(ValidationMessageDto.From)],
            Checks = [.. result.Checks.Select(CheckDto.From)],
            Reference = ReferenceSnapshotDto.From(result.Reference),
            Parts = model is null ? [] : [.. model.Parts.Select(p => preview ? PartDto.Preview(p) : PartDto.From(p))],
            Pivots = model is null ? [] : [.. model.Pivots.Select(p => new PivotDto(p.Id, p.Axis, Vec3Dto.From(p.Origin), p.OpenAngle))],
            Slides = model is null ? [] : [.. model.Slides.Select(s => new SlideDto(s.Id, s.Axis, s.OpenDistance))],
            Hardware = model is null ? [] : [.. model.Hardware.Select(HardwareItemDto.From)],
            Steps = model is null ? [] : [.. model.Steps.Select(AssemblyStepDto.From)],
            Summary = model is null ? [] : [.. model.Summary.Select(SummaryValueDto.From)],
            Extent = result.Extent is { } extent ? ExtentDto.From(extent) with { Top = ExtentTopDto.From(result.Result) } : null,
            BoardLayout = preview ? null : result.Layout is null ? [] : [.. result.Layout.Stocks.Select(StockBoardsDto.From)],
            Locked = result.Locked,
            BuyList = result.Layout is null ? [] : [.. result.Layout.BuyList.Select(BuyLineDto.From)],
            SheetLayout = result.Layout is { Sheets.Count: > 0 } ? [.. result.Layout.Sheets.Select(StockSheetsDto.From)] : null,
            Shopping = result.Shopping is { } shopping ? ShoppingDto.From(shopping, stores) : null,
            Glance = model is { Glance.Count: > 0 }
                ? [.. model.Glance.Select(f => new GlanceFactDto(f.Key, f.Value) { Note = f.Note })] : null,
            Assembly = model is { Assembly.Count: > 0 }
                ? [.. model.Assembly.Select(n => new AssemblyNoteDto(n.Letters, n.Text))] : null,
        };
    }
}

/// <summary>A hinge about a world axis through an origin in inches.</summary>
public sealed record PivotDto(
    string Id,
    Axis Axis,
    Vec3Dto Origin,
    [property: Description("Signed opening angle in degrees by the right-hand rule, from -180 to 180, excluding zero.")]
    decimal OpenAngle);

/// <summary>A slide along a world axis.</summary>
public sealed record SlideDto(
    string Id,
    Axis Axis,
    [property: Description("Signed nonzero opening distance in inches.")] decimal OpenDistance);

/// <summary>
/// The overall size of the build (CR-11): its minimum corner and size in decimal inches, and the
/// width (X), height (Y) and depth (Z) as a tape measure reads them, e.g. <c>91 1/2"</c>.
/// </summary>
public sealed record ExtentDto(Vec3Dto Min, Vec3Dto Size, string WidthText, string HeightText, string DepthText)
{
    /// <summary>The height to mark in place of <c>heightText</c>, when something the build only holds stands taller than it.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ExtentTopDto? Top { get; init; }

    public static ExtentDto From(PlanExtent extent) => new(
        Vec3Dto.From(extent.Min),
        Vec3Dto.From(extent.Size),
        DisplayText.Inches(extent.Size.X),
        DisplayText.Inches(extent.Size.Y),
        DisplayText.Inches(extent.Size.Z));
}

/// <summary>The build's own top, and its height as a tape measure reads it.</summary>
public sealed record ExtentTopDto(decimal Y, string Text)
{
    /// <summary>Where that height is measured from, for a build with things hanging below it. When absent, the build's lowest part.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public decimal? Foot { get; init; }

    public static ExtentTopDto? From(PlanResult? result) =>
        result?.Top is { } top ? new(top, DisplayText.Inches(top - (result.Foot ?? 0))) { Foot = result.Foot } : null;
}

/// <summary>The boards of one stock, all <c>boardLength</c> inches long, each with its pieces in cutting order.</summary>
public sealed record StockBoardsDto(string Stock, decimal BoardLength, int BoardCount, IReadOnlyList<BoardDto> Boards)
{
    public static StockBoardsDto From(StockBoards stock) =>
        new(stock.Stock, stock.BoardLength, stock.Boards.Count, [.. stock.Boards.Select(BoardDto.From)]);
}

/// <summary>One board: its pieces in cutting order and the length left over (kerfs counted).</summary>
public sealed record BoardDto(IReadOnlyList<BoardPieceDto> Pieces, decimal Leftover)
{
    public static BoardDto From(Board board) => new([.. board.Pieces.Select(BoardPieceDto.From)], board.Leftover);
}

/// <summary>A piece on a board: the part it makes, its letter (left out when the plan has none) and how many parts it yields once ripped.</summary>
public sealed record BoardPieceDto(string PartNumber, decimal Length, int Parts)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Letter { get; init; }

    public static BoardPieceDto From(BoardPiece piece) => new(piece.PartNumber, piece.Length, piece.Parts) { Letter = piece.Letter };
}

/// <summary>The sheets of one stock, all <c>width</c> × <c>length</c> inches.</summary>
public sealed record StockSheetsDto(string Stock, decimal Width, decimal Length, int SheetCount, IReadOnlyList<CutSheetDto> Sheets)
{
    /// <summary>The first cut direction. Older payloads without it use the lengthwise layout.</summary>
    public SheetCutDirection CutFirst { get; init; } = SheetCutDirection.Along;

    public static StockSheetsDto From(StockSheets stock) =>
        new(stock.Stock, stock.Width, stock.Length, stock.Sheets.Count, [.. stock.Sheets.Select(CutSheetDto.From)])
        {
            CutFirst = stock.CutFirst,
        };
}

/// <summary>One sheet: its strips in cutting order.</summary>
public sealed record CutSheetDto(IReadOnlyList<SheetStripDto> Strips)
{
    public static CutSheetDto From(CutSheet sheet) => new([.. sheet.Strips.Select(SheetStripDto.From)]);
}

/// <summary>One strip and the parts cut from it, in order.</summary>
public sealed record SheetStripDto(decimal Width, IReadOnlyList<SheetPartDto> Parts)
{
    public static SheetStripDto From(SheetStrip strip) => new(strip.Width, [.. strip.Parts.Select(SheetPartDto.From)]);
}

/// <summary>
/// A part as it lies on its strip: <c>width</c> across the strip, <c>length</c> along it, and <c>turned</c> when its
/// short side runs along the strip. <c>letter</c> is left out when the plan has none.
/// </summary>
public sealed record SheetPartDto(string PartNumber, decimal Width, decimal Length, bool Turned)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Letter { get; init; }

    /// <summary>Where it lies on its strip. When absent, the parts follow one another along it, a saw cut apart.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public SheetSpotDto? At { get; init; }

    public static SheetPartDto From(SheetPart part) => new(part.PartNumber, part.Width, part.Length, part.Turned)
    {
        Letter = part.Letter, At = part.At is { } at ? new(at.Along, at.Across) : null,
    };
}

/// <summary>A place on a strip, in inches: how far along it and how far across.</summary>
public sealed record SheetSpotDto(decimal Along, decimal Across);

/// <summary>What a buy-list line is bought as.</summary>
public enum BuyKindDto
{
    Board,
    Sheet,
}

/// <summary>One shopping-list line: <c>count</c> of <c>stock</c> at <c>length</c> inches; a sheet also has its <c>width</c>.</summary>
public sealed record BuyLineDto(string Stock, BuyKindDto Kind, decimal Length, int Count)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public decimal? Width { get; init; }

    public static BuyLineDto From(BuyLine line) => new(line.Stock, line.Kind switch
    {
        BuyKind.Board => BuyKindDto.Board,
        BuyKind.Sheet => BuyKindDto.Sheet,
        _ => throw new NotSupportedException($"Buy kind {line.Kind} has no API shape."),
    }, line.Length, line.Count) { Width = line.Width };
}

/// <summary>Which plan version answered.</summary>
public sealed record PlanRefDto(string Id, int Version);

/// <summary>
/// A value the engine changed, ignored or replaced (ST-04): <c>rawValue</c> is what was sent,
/// <c>usedValue</c> what was used (null when nothing was).
/// </summary>
public sealed record InputNoticeDto(string InputKey, InputNoticeKind Kind, string Message, string? RawValue, string? UsedValue)
{
    public static InputNoticeDto From(InputNotice notice) =>
        new(notice.InputKey, notice.Kind, notice.Message, notice.RawValue, notice.UsedValue);
}

/// <summary>
/// A validation message's severity on the wire: only these two, because <c>validation</c> never holds a
/// pass (CR-16 Req 6; passes are in <c>checks</c>). Shadows Core's enum of the same name in this namespace.
/// </summary>
public enum ValidationSeverity
{
    Error,
    Warning,
}

/// <summary>An error (blocks the model) or a warning (advice), with the numbers involved.</summary>
public sealed record ValidationMessageDto(
    ValidationSeverity Severity,
    string Code,
    string? InputKey,
    string Message,
    IReadOnlyDictionary<string, decimal> Values)
{
    /// <exception cref="ArgumentException">The message is a pass: it belongs in the checks only.</exception>
    public static ValidationMessageDto From(ValidationMessage message) =>
        new(message.Severity switch
            {
                Core.Results.ValidationSeverity.Error => ValidationSeverity.Error,
                Core.Results.ValidationSeverity.Warning => ValidationSeverity.Warning,
                _ => throw new ArgumentException($"{message.Code} is a pass: passes go in checks, not validation.", nameof(message)),
            },
            message.Code, message.InputKey, message.Message, message.Values);
}

/// <summary>
/// One check (CR-16 Req 1): <c>status</c> is how it shows (<c>ok</c>, <c>warn</c> or <c>fail</c>);
/// whether it blocked the build is the response's <c>outcome</c>. <c>title</c> is the plan's short
/// statement, or its message when it gave none; <c>detail</c> carries the numbers, already written
/// out. <c>limit</c> is set only by a size-limit check.
/// </summary>
public sealed record CheckDto(
    string Code,
    CheckStatus Status,
    string Title,
    string? Detail,
    string? InputKey,
    string? View,
    CheckLimitDto? Limit,
    IReadOnlyDictionary<string, decimal> Values,
    CheckFixDto? Fix)
{
    public static CheckDto From(ValidationMessage check) => new(
        check.Code, check.Status, check.Title ?? check.Message, check.Detail, check.InputKey, check.View,
        check.Limit is { } limit ? new CheckLimitDto(limit.Axis, limit.Value, limit.ValueText, limit.Label) : null,
        check.Values,
        check.Fix is { } fix ? new CheckFixDto(fix.Text, fix.Label, fix.Inputs) : null);
}

/// <summary>
/// A one-tap fix (CR-26): <c>text</c> says what changes, <c>label</c> is the pill's words, <c>inputs</c>
/// the values to set; configuring with them clears the check. Absent when the check has none.
/// </summary>
public sealed record CheckFixDto(string Text, string Label, IReadOnlyDictionary<string, string> Inputs);

/// <summary>
/// The limit a size check measured against: <c>axis</c> <c>y</c> for a height, <c>x</c> for a width;
/// <c>value</c> in inches, <c>valueText</c> as shown (e.g. <c>100"</c>); <c>label</c> the limit input's label.
/// </summary>
public sealed record CheckLimitDto(Axis Axis, decimal Value, string ValueText, string Label);

/// <summary>
/// The specs a configure call used: totes by input key, stock by id; and <c>choices</c>, the chosen row of each
/// catalog input by input key with its facts written out (CR-34). A custom value has no entry.
/// </summary>
public sealed record ReferenceSnapshotDto(
    IReadOnlyDictionary<string, ToteSpecDto> Totes,
    IReadOnlyDictionary<string, StockSpecDto> Stock,
    IReadOnlyDictionary<string, CatalogChoiceDto> Choices)
{
    public static ReferenceSnapshotDto From(ReferenceValues reference) => new(
        reference.Totes.ToDictionary(pair => pair.Key, pair => ToteSpecDto.From(pair.Value), StringComparer.Ordinal),
        reference.Stock.ToDictionary(pair => pair.Key, pair => StockSpecDto.From(pair.Value), StringComparer.Ordinal),
        reference.Choices.ToDictionary(pair => pair.Key, pair => CatalogChoiceDto.From(pair.Value), StringComparer.Ordinal));
}

/// <summary>A chosen catalog row: its name and facts in display order, plus an optional note.</summary>
public sealed record CatalogChoiceDto(string Id, string Name, IReadOnlyList<CatalogFactDto> Facts, string? Note)
{
    public static CatalogChoiceDto From(CatalogChoice choice) => new(
        choice.Id, choice.Name, [.. choice.Facts.Select(f => new CatalogFactDto(f.Label, f.Text))], choice.Note);
}

/// <summary>One fact, e.g. label <c>Rim width</c>, text <c>20 1/4"</c>.</summary>
public sealed record CatalogFactDto(string Label, string Text);

/// <summary>A tote model's full spec, as the plan received it. Lengths in decimal inches.</summary>
public sealed record ToteSpecDto(
    string Id,
    string DisplayName,
    string Brand,
    string Model,
    string Store,
    decimal NominalGallons,
    decimal RimWidth,
    decimal Depth,
    decimal HeightWithLid,
    decimal LipHeight,
    decimal RimThickness,
    bool Verified)
{
    public static ToteSpecDto From(ToteSpec tote) => new(
        tote.Id, tote.DisplayName, tote.Brand, tote.Model, tote.Store, tote.NominalGallons,
        tote.RimWidth, tote.Depth, tote.HeightWithLid, tote.LipHeight, tote.RimThickness, tote.Verified);
}

/// <summary>A lumber stock's actual sizes and the lengths it is sold in (inches).</summary>
public sealed record StockSpecDto(
    string Id,
    string DisplayName,
    decimal ActualThickness,
    decimal ActualWidth,
    bool Treated,
    IReadOnlyList<decimal> LengthsAvailable,
    StockKind Kind,
    bool Glazing)
{
    public static StockSpecDto From(StockSpec stock) => new(
        stock.Id, stock.DisplayName, stock.ActualThickness, stock.ActualWidth, stock.Treated, stock.LengthsAvailable, stock.Kind, stock.Glazing);
}

/// <summary>A purchased item and how many.</summary>
public sealed record HardwareItemDto(string Code, string Name, int Quantity, HardwareUnit Unit, string? Note)
{
    public static HardwareItemDto From(HardwareItem item) => new(item.Code, item.Name, item.Quantity, item.Unit, item.Note);
}

/// <summary>
/// One assembly step: the part numbers and hardware it uses, and (CR-21) its phase and words.
/// <c>phase</c>, <c>caption</c>, <c>check</c> and <c>caution</c> are left out when the plan gave none;
/// <c>people</c> is 1 or 2; <c>worksOn</c> lists part ids the step works on without installing them.
/// </summary>
public sealed record AssemblyStepDto(int Number, string TitleKey, string Title, IReadOnlyList<string> PartNumbers,
    IReadOnlyList<string> HardwareCodes)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Phase { get; init; }

    /// <summary>Camera direction for this step. When absent, use the plan's default view.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Vec3Dto? View { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Caption { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Check { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Caution { get; init; }

    /// <summary>A shortcut or reason that helps. When absent, the step has none.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Tip { get; init; }

    public int People { get; init; } = 1;

    public IReadOnlyList<string> WorksOn { get; init; } = [];

    /// <summary>Whether this step fastens a wall-hung build to the wall. Defaults to false.</summary>
    public bool Anchor { get; init; }

    /// <summary>Parts drawn instead of the build for this step only; none of them is counted. When absent, draw the build.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<PartDto>? Layout { get; init; }

    /// <summary>Short lines the caption points at. When absent, the step has none.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Lines { get; init; }

    /// <summary>How many of each hardware code the step uses. When absent, the step doesn't count them.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyDictionary<string, int>? HardwareCounts { get; init; }

    /// <summary>What the step's picture shows. When absent, the plan's steps don't describe their pictures.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public StepPictureDto? Picture { get; init; }

    public static AssemblyStepDto From(AssemblyStep step) =>
        new(step.Number, step.TitleKey, step.Title, step.PartNumbers, step.HardwareCodes)
        {
            Phase = step.Phase, Caption = step.Caption, Check = step.Check, Caution = step.Caution, Tip = step.Tip,
            People = step.People, WorksOn = step.WorksOn, Anchor = step.Anchor,
            View = step.View is { } view ? Vec3Dto.From(view) : null,
            Layout = step.Layout is { } layout ? [.. layout.Select(PartDto.From)] : null,
            Lines = step.Lines.Count > 0 ? step.Lines : null,
            HardwareCounts = step.HardwareCounts.Count > 0 ? step.HardwareCounts : null,
            Picture = step.Picture is { } picture ? StepPictureDto.Of(picture) : null,
        };
}

/// <summary>
/// A labelled result (PE-D9). A polymorphic type: <c>kind</c> is <c>single</c> (one number) or
/// <c>table</c>.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(SingleSummaryValueDto), "single")]
[JsonDerivedType(typeof(TableSummaryValueDto), "table")]
public abstract record SummaryValueDto
{
    public required string Key { get; init; }
    public required string Label { get; init; }

    /// <summary>Shown in the headline strip.</summary>
    public required bool IsHeadline { get; init; }

    public static SummaryValueDto From(SummaryValue value) => value switch
    {
        SingleSummaryValue single => new SingleSummaryValueDto
        {
            Key = single.Key, Label = single.Label, IsHeadline = single.IsHeadline,
            Value = single.Value, Unit = single.Unit, Text = DisplayText.For(single.Value, single.Unit),
            ShowInHolds = single.ShowInHolds,
        },
        TableSummaryValue table => new TableSummaryValueDto
        {
            Key = table.Key, Label = table.Label, IsHeadline = table.IsHeadline,
            Columns = table.Columns,
            Rows = [.. table.Rows.Select(row => (IReadOnlyList<SummaryCellDto>)[.. row.Select(SummaryCellDto.From)])],
        },
        _ => throw new NotSupportedException($"Summary value {value.GetType().Name} has no API shape."),
    };
}

/// <summary>One labelled number with its display text, e.g. Wide 114 in, <c>114"</c>.</summary>
public sealed record SingleSummaryValueDto : SummaryValueDto
{
    public required decimal Value { get; init; }
    public required SummaryUnit Unit { get; init; }

    /// <summary>Include this number in the Holds cell.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool ShowInHolds { get; init; }

    [Description(DisplayText.SummaryTextDescription)]
    public required string Text { get; init; }
}

/// <summary>A small labelled table, e.g. Rail heights: Row / Rail top.</summary>
public sealed record TableSummaryValueDto : SummaryValueDto
{
    public required IReadOnlyList<string> Columns { get; init; }

    /// <summary>One cell per column in every row.</summary>
    public required IReadOnlyList<IReadOnlyList<SummaryCellDto>> Rows { get; init; }
}

/// <summary>A table cell: <c>kind</c> is <c>text</c> or <c>number</c> (with its unit and display text).</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(TextCellDto), "text")]
[JsonDerivedType(typeof(NumberCellDto), "number")]
public abstract record SummaryCellDto
{
    public static SummaryCellDto From(SummaryCell cell) => cell switch
    {
        TextCell text => new TextCellDto(text.Text),
        NumberCell number => new NumberCellDto(number.Value, number.Unit, DisplayText.For(number.Value, number.Unit)),
        _ => throw new NotSupportedException($"Summary cell {cell.GetType().Name} has no API shape."),
    };
}

public sealed record TextCellDto(string Text) : SummaryCellDto;

public sealed record NumberCellDto(
    decimal Value, SummaryUnit Unit, [property: Description(DisplayText.SummaryTextDescription)] string Text) : SummaryCellDto;
