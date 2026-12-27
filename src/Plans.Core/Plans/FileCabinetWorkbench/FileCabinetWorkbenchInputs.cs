using Plans.Core.Inputs;

namespace Plans.Core.Plans.FileCabinetWorkbench;

/// <summary>The workbench's inputs, exactly as EP-File-Cabinet-Workbench/ST-01 Req 4 lists them (ranges FC-D25, FC-D44, FC-D47).</summary>
public static class FileCabinetWorkbenchInputs
{
    public static class Keys
    {
        public const string CabinetWidth = "cabinetWidth";
        public const string CabinetDepth = "cabinetDepth";
        public const string CabinetHeight = "cabinetHeight";
        public const string CabinetsPerUnit = "cabinetsPerUnit";
        public const string Layout = "layout";
        public const string BaseHeight = "baseHeight";
        public const string CounterHeight = "counterHeight";
        public const string StationWidth = "stationWidth";
        public const string SawDrop = "sawDrop";
    }

    public static class LayoutOptions
    {
        public const string OneUnit = "one-unit";
        public const string TwoUnitsSaw = "two-units-saw";
    }

    private const decimal Sixteenth = 0.0625m;
    private const string Cabinets = "Your cabinets";
    private const string Station = "Miter saw station";

    private static readonly VisibleWhen WhenStation = new(Keys.Layout, LayoutOptions.TwoUnitsSaw);

    public static InputSchema Schema() => new(
    [
        new NumberInput
        {
            Key = Keys.CabinetWidth, Label = "Cabinet width", Group = Cabinets, Order = 10,
            Help = "Measure one cabinet at its widest point.",
            Unit = NumberUnit.Inches, Min = 12, Max = 18, Step = Sixteenth, Default = 15,
        },
        new NumberInput
        {
            Key = Keys.CabinetDepth, Label = "Cabinet depth", Group = Cabinets, Order = 20,
            Help = "Back to front, without the drawer pulls.",
            Unit = NumberUnit.Inches, Min = 18, Max = 30, Step = Sixteenth, Default = 19,
        },
        new NumberInput
        {
            Key = Keys.CabinetHeight, Label = "Cabinet height", Group = Cabinets, Order = 30,
            Help = "Floor to the top of the cabinet.",
            Unit = NumberUnit.Inches, Min = 24, Max = 30, Step = Sixteenth, Default = 27.5m,
        },
        new NumberInput
        {
            Key = Keys.CabinetsPerUnit, Label = "Cabinets per unit", Group = Cabinets, Order = 40,
            Help = "As many as fit an 8 ft sheet: the plan tells you when yours are too many.",
            Unit = NumberUnit.Count, Min = 1, Max = 7, Step = 1, Default = 3,
        },
        new ChoiceInput
        {
            Key = Keys.Layout, Label = "Layout", Group = "Layout", Order = 50,
            Options = [new(LayoutOptions.OneUnit, "One box"), new(LayoutOptions.TwoUnitsSaw, "Two boxes with a miter saw station")],
            Default = LayoutOptions.TwoUnitsSaw,
        },
        new NumberInput
        {
            Key = Keys.BaseHeight, Label = "Base height", Group = "Base", Order = 60,
            Help = "How high the base lifts the boxes. At 3 1/2 the 2x4 frame sits on the floor and needs no feet.",
            Unit = NumberUnit.Inches, Min = 3.5m, Max = 10, Step = 0.25m, Default = 7,
        },
        new NumberInput
        {
            Key = Keys.StationWidth, Label = "Station width", Group = Station, Order = 70,
            Help = "Clear space between the units for the saw, with the shop vac below.", VisibleWhen = WhenStation,
            Unit = NumberUnit.Inches, Min = 24, Max = 36, Step = Sixteenth, Default = 30,
        },
        new NumberInput
        {
            Key = Keys.SawDrop, Label = "Saw drop", Group = Station, Order = 80,
            Help = "Measure your saw from the bottom of its base to the top of its table.", VisibleWhen = WhenStation,
            Unit = NumberUnit.Inches, Min = 2, Max = 6, Step = Sixteenth, Default = 3.75m,
        },
    ]);

    /// <summary>
    /// Version 2 (FC-D58): the counter's height in place of the base's, and every size in eighths, so every cut and mark
    /// lands on one.
    /// </summary>
    public static InputSchema SchemaV2() => new(
    [
        .. Schema().Inputs.Select(input => input switch
        {
            { Key: Keys.BaseHeight } => new NumberInput
            {
                Key = Keys.CounterHeight, Label = "Counter height", Group = "Counter", Order = input.Order,
                Help = "Floor to the top of the counter. The feet make up whatever your cabinets don't.",
                Unit = NumberUnit.Inches, Min = 30, Max = 42, Step = 0.5m, Default = 37,
            },
            NumberInput { Key: Keys.CabinetsPerUnit } count => count with { Label = "Cabinets in each box" },
            NumberInput { Step: Sixteenth } inches => inches with
            {
                Step = 0.125m,
                Label = inches.Key switch
                {
                    Keys.StationWidth => "Saw station width",
                    Keys.SawDrop => "Saw base to table",
                    _ => inches.Label,
                },
            },
            ChoiceInput layout => layout with
            {
                Options = [new(LayoutOptions.OneUnit, "One box"), new(LayoutOptions.TwoUnitsSaw, "With a miter saw")],
            },
            _ => input,
        }),
    ]);
}
