using System.Globalization;
using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Results;
using Plans.Core.Shopping;
using Plans.Core.Units;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Plans.Pdf;

/// <summary>
/// The build as a printable PDF (EP-Builds-and-Guide/ST-08), US Letter: cover, shopping list, cut list, cutting diagram
/// and steps, with their pictures (ST-09). It reads the configure result and computes no numbers of its own. Nothing here names a plan, and nothing
/// here checks who may have it: the caller does that before configuring with <c>owned</c>.
/// </summary>
public static class PlanPdf
{
    private static readonly Uri LiveSite = new("https://www.cutonce.build");
    private const string Font = "Barlow";

    /// <summary>The width inside the margins of a Letter page, in points: 8.5in less two 0.5in margins.</summary>
    private const float PageWidth = 540;

    private const string Faint = "#D9D9D9";

    private static readonly string Logo;

    static PlanPdf()
    {
        // Community license: see docs/adr/0013 for who qualifies and when to check again.
        QuestPDF.Settings.License = LicenseType.Community;
        foreach (var file in new[] { "Barlow-Regular.ttf", "Barlow-SemiBold.ttf" })
        {
            using var font = Asset(file);
            QuestPDF.Drawing.FontManager.RegisterFontFromStream(font);
        }

        using var logo = new StreamReader(Asset("cut-once-logo.svg"));
        Logo = logo.ReadToEnd();
    }

    private static Stream Asset(string name) => typeof(PlanPdf).Assembly.GetManifestResourceStream(name)
        ?? throw new InvalidOperationException($"{name} isn't embedded in Plans.Pdf.");

    /// <param name="build">A configure result that is <see cref="ConfigureOutcome.Ok"/> and not the locked preview.</param>
    /// <param name="schema">The inputs of the plan version that answered.</param>
    /// <param name="orderNumber">The purchase's order number for a paid plan; null for a free one.</param>
    /// <param name="date">The date it was made.</param>
    /// <param name="siteUrl">The site the cover's link opens; the live site when null.</param>
    public static byte[] Build(ConfigureResult build, InputSchema schema, string? orderNumber, DateOnly date, Uri? siteUrl = null)
    {
        ArgumentNullException.ThrowIfNull(build);
        ArgumentNullException.ThrowIfNull(schema);
        if (build.Outcome != ConfigureOutcome.Ok || build.Locked == true
            || build is not { Plan: { } plan, Result: { } result, Reference: not null, Layout: not null, Shopping: { } shopping, Extent: { } extent })
            throw new ArgumentException("Only a whole, valid build makes a PDF.", nameof(build));

        return Document.Create(document => document.Page(page =>
        {
            page.Size(PageSizes.Letter);
            page.Margin(0.5f, Unit.Inch);
            // No ligatures: "fi" stays two letters when the text is searched or copied.
            page.DefaultTextStyle(text => text.FontFamily(Font).FontSize(10).FontColor(Colors.Black)
                .DisableFontFeature(FontFeatures.StandardLigatures));
            page.Footer().AlignRight().Text(text =>
            {
                text.DefaultTextStyle(style => style.FontSize(8));
                text.Span($"{plan.Name} · page ");
                text.CurrentPageNumber();
                text.Span(" of ");
                text.TotalPages();
            });
            page.Content().Column(column =>
            {
                column.Item().Element(c => Cover(c, build, plan, schema, extent, orderNumber, date, result, siteUrl));
                column.Item().PageBreak();
                column.Item().Element(c => Shopping(c, shopping, build, result));
                column.Item().PageBreak();
                column.Item().Element(c => CutList(c, build, result));
                column.Item().PageBreak();
                column.Item().Element(c => Diagram(c, build, result));
                column.Item().PageBreak();
                column.Item().Element(c => Steps(c, result, plan.DefaultView));
            });
        })).GeneratePdf();
    }

    private static void Heading(ColumnDescriptor column, string text) =>
        column.Item().PaddingBottom(8).Text(text).FontSize(18).SemiBold();

    private static void Cover(IContainer container, ConfigureResult build, PlanIdentity plan, InputSchema schema,
        PlanExtent extent, string? orderNumber, DateOnly date, PlanResult result, Uri? siteUrl) => container.Column(column =>
    {
        column.Spacing(8);
        column.Item().Width(130).Svg(Logo);
        column.Item().PaddingTop(16).Text(plan.Name).FontSize(30).SemiBold();
        column.Item().Text($"Version {plan.Version}");
        column.Item().PaddingTop(8).Text("Overall size").SemiBold();
        // Where something it holds stands taller, like a saw over a counter, the plan's own sizes say it.
        column.Item().Text(result.Top is null
            ? $"{InchFormatter.Format(extent.Size.X)} W × {InchFormatter.Format(extent.Size.Y)} H × {InchFormatter.Format(extent.Size.Z)} D"
            : string.Join(" × ", result.Summary.OfType<SingleSummaryValue>().Where(s => s.Unit == SummaryUnit.Inches).Take(3)
                .Select(s => $"{InchFormatter.Format(s.Value)} {s.Label.ToLowerInvariant()}")))
            .FontSize(20);

        var changes = Changes(build, schema);
        if (changes.Count > 0)
        {
            column.Item().PaddingTop(8).Text("Changed from the standard build").SemiBold();
            foreach (var line in changes)
                column.Item().Text(line);
        }

        var address = PageAddress(plan.Id, build.Inputs, schema, siteUrl);
        column.Item().PaddingTop(8).Text("Open this build again").SemiBold();
        column.Item().Hyperlink(address).Text(address);
        column.Item().PaddingTop(8).Text($"Made {date.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture)}");
        if (orderNumber is not null)
            column.Item().Text($"Order {orderNumber}");
        if (plan.WallHung)
            column.Item().PaddingTop(16).Border(1).Padding(8).Text(PlanIdentity.WallHungNotice);

        // Last, and shrunk to what is left, so a long list of changes never pushes the cover onto a second page.
        var picture = PlanPictures.Cover(result, plan.DefaultView);
        column.Item().ScaleToFit().AlignCenter().Width(picture.Width).Height(picture.Height).Svg(picture.Svg());
    });

    /// <summary>The page address that reopens this build: the plan page leaves defaults out of its query.</summary>
    public static string PageAddress(string planId, IReadOnlyDictionary<string, string> inputs, InputSchema schema,
        Uri? siteUrl = null)
    {
        var page = new Uri(siteUrl ?? LiveSite, $"/{planId}").AbsoluteUri;
        var query = string.Join('&', Changed(inputs, schema)
            .Select(input => $"{Uri.EscapeDataString(input.Key)}={Uri.EscapeDataString(input.Value)}"));
        return query.Length == 0 ? page : $"{page}?{query}";
    }

    /// <summary>The canonical inputs that differ from their default, in the order the plan page's address has them.</summary>
    private static IEnumerable<KeyValuePair<string, string>> Changed(
        IReadOnlyDictionary<string, string> inputs, InputSchema schema) =>
        inputs.Where(input => input.Value != DefaultText(Definition(schema, input.Key)));

    private static string? DefaultText(InputDefinition input) => input switch
    {
        // The canonical number form: no trailing zeros.
        NumberInput number => number.Default?.ToString("0.############################", CultureInfo.InvariantCulture),
        ChoiceInput choice => choice.Default,
        BoolInput boolean => boolean.Default ? "true" : "false",
        CatalogRefInput catalog => catalog.Default,
        _ => null,
    };

    /// <summary>"Bays: 3" for each changed input, in the form's order.</summary>
    private static List<string> Changes(ConfigureResult build, InputSchema schema) =>
        [.. Changed(build.Inputs, schema)
            .Select(input => (Definition: Definition(schema, input.Key), input.Value))
            .OrderBy(input => input.Definition.Order)
            .Select(input => $"{input.Definition.Label}: {Words(build, input.Definition, input.Value)}")];

    private static InputDefinition Definition(InputSchema schema, string key) => schema.Inputs.First(i => i.Key == key);

    private static string Words(ConfigureResult build, InputDefinition input, string value) => input switch
    {
        NumberInput { Unit: NumberUnit.Inches } => build.InputText[input.Key] + "\"",
        ChoiceInput choice => choice.Options.FirstOrDefault(o => o.Value == value)?.Label ?? value,
        BoolInput => value == "true" ? "Yes" : "No",
        CatalogRefInput => build.Reference!.Choices.GetValueOrDefault(input.Key)?.Name
            ?? (value == CatalogRefInput.Custom ? "Custom" : value),
        _ => value,
    };

    private static void Shopping(IContainer container, ShoppingList shopping, ConfigureResult build, PlanResult result) => container.Column(column =>
    {
        Heading(column, "Shopping list");
        // The plans with the redesigned pages list lumber and hardware apart, as those pages do (SS-D28).
        var lumber = build.Layout!.BuyList.Select(ShoppingListBuilder.LumberId).ToHashSet(StringComparer.Ordinal);
        var groups = result.Steps.All(s => s.Picture is null) ? shopping.Groups : shopping.Groups.SelectMany(group =>
            group.Key != ShoppingList.MaterialsKey ? [group] : new[]
            {
                group with { Title = "Lumber", Lines = [.. group.Lines.Where(l => lumber.Contains(l.Id))] },
                group with { Title = "Hardware", Lines = [.. group.Lines.Where(l => !lumber.Contains(l.Id))] },
            }).Where(group => group.Lines.Count > 0);
        foreach (var group in groups)
        {
            column.Item().PaddingTop(8).Text(group.Note is null ? group.Title : $"{group.Title} · {group.Note}").SemiBold();
            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.ConstantColumn(50);
                    columns.RelativeColumn();
                    columns.ConstantColumn(70);
                    columns.ConstantColumn(70);
                });
                table.Header(header =>
                {
                    foreach (var title in new[] { "Qty", "Item", "Price each", "Line total" })
                        header.Cell().BorderBottom(1).PaddingVertical(2).Text(title).SemiBold();
                });
                foreach (var line in group.Lines)
                {
                    Cell().Text(line.Unit == ShoppingUnit.Feet ? $"{line.Quantity} ft" : $"{line.Quantity}");
                    Cell().Text(line.Use is null ? line.Item : $"{line.Item} ({line.Use})");
                    Cell().Text(line.PriceEach is { } each ? Money(each) : "");
                    Cell().Text(line.PriceEach is { } price ? Money(line.Quantity * price) : "");
                }

                IContainer Cell() => table.Cell().BorderBottom(0.5f).BorderColor(Faint).PaddingVertical(3).PaddingRight(4);
            });
        }

        column.Item().PaddingTop(8).Text($"Home Depot estimate: {Money(shopping.Estimate)}").FontSize(13).SemiBold();
        column.Item().Text("Prices are our guesses. Prices vary by store.");

        if (result.Hardware.Count > 0)
        {
            column.Item().PaddingTop(12).Text("Hardware this build uses").SemiBold();
            foreach (var item in result.Hardware)
            {
                var count = item.Unit == HardwareUnit.Feet ? $"{item.Quantity} ft" : $"{item.Quantity}";
                column.Item().Text($"{count} × {item.Name}{(item.Note is null ? "" : $" · {item.Note}")}");
            }
        }
    });

    private static string Money(int cents) => "$" + (cents / 100m).ToString("#,##0.00", CultureInfo.InvariantCulture);

    private static void CutList(IContainer container, ConfigureResult build, PlanResult result) => container.Column(column =>
    {
        Heading(column, "Cut list");
        column.Item().Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.ConstantColumn(34);
                columns.RelativeColumn(3);
                columns.ConstantColumn(28);
                columns.RelativeColumn(3);
                columns.RelativeColumn(2);
                columns.RelativeColumn(4);
            });
            table.Header(header =>
            {
                foreach (var title in new[] { "Letter", "Part", "Qty", "Length × width × thickness", "Stock", "Cuts and notes" })
                    header.Cell().BorderBottom(1).PaddingVertical(2).PaddingRight(4).Text(title).SemiBold();
            });

            var rows = result.Parts.Where(p => p.Role == PartRole.Cut && p.Letter is not null)
                .GroupBy(p => p.PartNumber)
                .OrderBy(g => g.First().Letter!.Length).ThenBy(g => g.First().Letter, StringComparer.Ordinal);
            foreach (var row in rows)
            {
                var part = row.First(); // identical parts share a size and cuts (PE-D7)
                Cell().Text(part.Letter!).SemiBold();
                Cell().Text(CommonName([.. row.Select(p => p.Name)]));
                Cell().Text($"{row.Count()}");
                Cell().Text(
                    $"{InchFormatter.Format(part.Length)} × {InchFormatter.Format(part.Width)} × {InchFormatter.Format(part.Thickness)}");
                Cell().Text(StockName(build, part.Stock));
                Cell().Text(Notes(part));
            }

            IContainer Cell() =>
                table.Cell().BorderBottom(0.5f).BorderColor(Faint).ShowEntire().PaddingVertical(3).PaddingRight(4);
        });
    });

    private static string StockName(ConfigureResult build, string stock) => build.Reference!.Stock[stock].DisplayName;

    /// <summary>One name for parts that share a letter, as the build page words it (commonName in plan-top.ts; both pass the epic's golden cases).</summary>
    internal static string CommonName(IReadOnlyList<string> names)
    {
        var heads = names.Select(n => n.Split(',')[0]).ToList();
        var words = heads.Select(h => h.Split(' ')).ToList();
        var text = words.All(w => w.Length == words[0].Length)
            ? string.Join(' ', words[0].Where((word, i) => words.All(other => other[i] == word)))
            : "";
        if (text.Length == 0)
            text = string.Join(" / ", heads.Distinct());
        return char.ToUpperInvariant(text[0]) + text[1..];
    }

    /// <summary>The CR-29 note for angled cuts, then the holes and slots, counted by size.</summary>
    private static string Notes(Part part)
    {
        var notes = new List<string>();
        if (CutNotes.For(part) is { } angled)
            notes.Add(angled);
        notes.AddRange(part.Cuts.OfType<Hole>().GroupBy(h => h.Diameter).Select(g =>
            $"{g.Count()} {(g.Count() == 1 ? "hole" : "holes")}, {InchFormatter.Format(g.Key)} across"));
        notes.AddRange(part.Cuts.OfType<Slot>().GroupBy(s => (s.Width, s.Length)).Select(g =>
            $"{g.Count()} {(g.Count() == 1 ? "slot" : "slots")}, {InchFormatter.Format(g.Key.Width)} wide × {InchFormatter.Format(g.Key.Length)} deep"));
        return string.Join("; ", notes);
    }

    private static void Diagram(IContainer container, ConfigureResult build, PlanResult result) => container.Column(column =>
    {
        var layout = build.Layout!;
        Heading(column, "Cutting diagram");
        column.Item().PaddingBottom(6).Text(
            $"Black lines between pieces are the saw kerf ({InchFormatter.Format(Core.Layout.BoardLayouter.Kerf)}). Grey is offcut.");

        foreach (var stock in layout.Stocks)
        {
            var scale = PageWidth / (float)stock.BoardLength;
            for (var i = 0; i < stock.Boards.Count; i++)
            {
                var board = stock.Boards[i];
                var offcut = board.Leftover > 0 ? $" · offcut {InchFormatter.Format(board.Leftover)}" : "";
                column.Item().ShowEntire().PaddingBottom(8).Column(one =>
                {
                    one.Item().Text($"{StockName(build, stock.Stock)} · board {i + 1} of {stock.Boards.Count} · "
                        + $"{InchFormatter.Format(stock.BoardLength, LengthStyle.Size)}{offcut}");
                    one.Item().PaddingTop(2).Height(46).Layers(layers => Board(layers, build, result, stock, board, scale));
                });
            }
        }

        foreach (var stock in layout.Sheets)
        {
            var scale = PageWidth / (float)stock.Length;
            for (var i = 0; i < stock.Sheets.Count; i++)
            {
                var sheet = stock.Sheets[i];
                column.Item().ShowEntire().PaddingBottom(10).Column(one =>
                {
                    one.Item().Text($"{StockName(build, stock.Stock)} · sheet {i + 1} of {stock.Sheets.Count}");
                    one.Item().PaddingTop(2).Height((float)stock.Width * scale).Layers(layers => Sheet(layers, stock, sheet, scale));
                });
            }
        }
    });

    private static void Board(LayersDescriptor layers, ConfigureResult build, PlanResult result, Core.Layout.StockBoards stock,
        Core.Layout.Board board, float scale)
    {
        const float high = 30;
        const float below = 39;
        layers.PrimaryLayer().Height(high).Border(0.75f).Background(Faint);

        var stockWidth = build.Reference!.Stock[stock.Stock].ActualWidth;
        var at = 0m;
        foreach (var piece in board.Pieces)
        {
            var x = (float)at * scale;
            var width = (float)piece.Length * scale;
            var letter = piece.Letter ?? piece.PartNumber;
            var length = InchFormatter.Format(piece.Length);
            if (piece.Parts > 1)
            {
                // Ripped: equal strips along the length, a kerf between them, any spare width left grey.
                var strip = result.Parts.First(p => p.PartNumber == piece.PartNumber).Width;
                var tall = (float)(strip / stockWidth) * high;
                var step = (float)((strip + Core.Layout.BoardLayouter.Kerf) / stockWidth) * high;
                for (var i = 0; i < piece.Parts; i++)
                {
                    Box(layers, x, i * step, width, tall);
                    Label(layers, x + width / 2, i * step + tall / 2, letter, Math.Min(9, tall * 0.8f));
                    if (i > 0)
                        Kerf(layers, x, i * step - (step - tall), width, step - tall);
                }
                Label(layers, x + width / 2, below, length, 8);
            }
            else
            {
                Box(layers, x, 0, width, high);
                var text = $"{letter} · {length}";
                if (Fits(text, 9, width))
                    Label(layers, x + width / 2, high / 2, text, 9);
                else
                {
                    Label(layers, x + width / 2, high / 2, letter, 8);
                    Label(layers, x + width / 2, below, length, 8);
                }
            }

            at += piece.Length + Core.Layout.BoardLayouter.Kerf;
            if (at <= stock.BoardLength)
                Kerf(layers, x + width, 0, (float)Core.Layout.BoardLayouter.Kerf * scale, high);
        }
    }

    private static void Sheet(LayersDescriptor layers, Core.Layout.StockSheets stock, Core.Layout.CutSheet sheet, float scale)
    {
        const decimal kerf = Core.Layout.BoardLayouter.Kerf;
        var across = stock.CutFirst == Core.Layout.SheetCutDirection.Across;
        // How far a strip runs, and how much room the strips share.
        var (run, span) = across ? (stock.Width, stock.Length) : (stock.Length, stock.Width);
        // The primary layer fills the height the caller set from the sheet's width.
        layers.PrimaryLayer().Extend().Border(0.75f).Background(Faint);

        var over = 0m;
        foreach (var strip in sheet.Strips)
        {
            var along = 0m;
            foreach (var part in strip.Parts)
            {
                if (part.At is { } at)
                {
                    Placed(at, part);
                    continue;
                }

                // Cut first across: strips run across the sheet's width and follow one another along its length.
                var (x, y, width, height) = across
                    ? ((float)over * scale, (float)along * scale, (float)part.Width * scale, (float)part.Length * scale)
                    : ((float)along * scale, (float)over * scale, (float)part.Length * scale, (float)part.Width * scale);
                Box(layers, x, y, width, height);
                // The cut across the strip, after this part.
                if (along + part.Length + kerf <= run)
                    Kerf(layers, across ? x : x + width, across ? y + height : y,
                        across ? (float)strip.Width * scale : (float)kerf * scale,
                        across ? (float)kerf * scale : (float)strip.Width * scale);

                SheetLabel(part, x, y, width, height, turn: across && height > width);
                along += part.Length + kerf;
            }
            // The cut that frees the strip.
            if (over + strip.Width + kerf <= span)
            {
                var edge = (float)(over + strip.Width) * scale;
                Kerf(layers, across ? edge : 0, across ? 0 : edge,
                    (float)(across ? kerf : run) * scale, (float)(across ? run : kerf) * scale);
            }
            over += strip.Width + kerf;
        }

        // A part with a place of its own, and the cuts along its two far sides.
        void Placed(Core.Layout.SheetSpot at, Core.Layout.SheetPart part)
        {
            var (x, y, width, height) = ((float)at.Along * scale, (float)at.Across * scale, (float)part.Length * scale, (float)part.Width * scale);
            Box(layers, x, y, width, height);
            if (at.Along + part.Length + kerf <= stock.Length)
                Kerf(layers, x + width, y, (float)kerf * scale, height);
            if (at.Across + part.Width + kerf <= stock.Width)
                Kerf(layers, x, y + height, width, (float)kerf * scale);
            SheetLabel(part, x, y, width, height, turn: height > width);
        }

        void SheetLabel(Core.Layout.SheetPart part, float x, float y, float width, float height, bool turn)
        {
            var text = $"{part.Letter ?? part.PartNumber} · {InchFormatter.Format(part.Length)} × {InchFormatter.Format(part.Width)}";
            var (longSide, shortSide) = turn ? (height, width) : (width, height);
            var size = Math.Clamp(Math.Min((longSide - 4) / (text.Length * CharWidth), shortSide * 0.7f), 4, 10);
            Label(layers, x + width / 2, y + height / 2, text, size, turn);
        }
    }

    /// <summary>About one character of Barlow, per point of font size.</summary>
    private const float CharWidth = 0.5f;

    private static bool Fits(string text, float size, float width) => text.Length * size * CharWidth <= width - 4;

    private static void Box(LayersDescriptor layers, float x, float y, float width, float height) =>
        layers.Layer().OffsetX(x).OffsetY(y).Width(width).Height(height).Border(0.5f).Background(Colors.White);

    private static void Kerf(LayersDescriptor layers, float x, float y, float width, float height) =>
        layers.Layer().OffsetX(x).OffsetY(y).Width(width).Height(height).Background(Colors.Black);

    /// <summary>One line of text centred on a point, turned to read up the page when asked.</summary>
    private static void Label(LayersDescriptor layers, float x, float y, string text, float size, bool turn = false)
    {
        const float room = 200;
        var high = size * 1.4f;
        // Rotate turns about the centre of what it holds: the size is fixed both sides of it, so that is the point.
        var box = layers.Layer().OffsetX(x - room / 2).OffsetY(y - high / 2).Width(room).Height(high);
        if (turn)
            box = box.Rotate(-90).Width(room).Height(high);
        box.AlignCenter().Text(text).FontSize(size).LineHeight(1);
    }

    private static void Steps(IContainer container, PlanResult result, Vec3 defaultView) => container.Column(column =>
    {
        Heading(column, "Steps");
        var pictures = PlanPictures.Steps(result, defaultView);
        string? phase = null;
        foreach (var (step, picture) in result.Steps.Zip(pictures))
        {
            var opens = step.Phase is not null && step.Phase != phase;
            phase = step.Phase;
            column.Item().ShowEntire().PaddingBottom(10).Column(card =>
            {
                if (opens)
                    card.Item().PaddingBottom(6).Text(step.Phase!).FontSize(13).SemiBold();
                card.Item().Row(row =>
                {
                    row.ConstantItem(22).PaddingTop(2).AlignLeft().Width(12).Height(12).Border(1); // the tick box
                    row.RelativeItem().PaddingRight(8).Column(words =>
                    {
                        words.Spacing(2);
                        words.Item().Text($"{step.Number}. {step.Title}{(step.People > 1 ? $" · {step.People} people" : "")}")
                            .FontSize(11).SemiBold();
                        if (step.Caption is not null)
                            words.Item().Text(step.Caption);
                        if (step.Lines.Count > 0)
                            words.Item().Text(string.Join("; ", step.Lines));
                        if (step.Check is not null)
                            words.Item().Text($"Check: {step.Check}");
                        if (step.Caution is not null)
                            words.Item().Text($"Caution: {step.Caution}");
                        if (step.Tip is not null)
                            words.Item().Text($"Tip: {step.Tip}");
                        if (step.Anchor)
                            words.Item().Text("Anchor: tick only when it's into the studs").SemiBold();
                    });
                    if (picture.Faces.Count == 0)
                        return; // a step before anything is cut, such as checking your tools
                    row.ConstantItem(PlanPictures.StepBox).AlignCenter().Width(picture.Width).Height(picture.Height)
                        .Svg(picture.Svg());
                });
            });
        }
    });
}
