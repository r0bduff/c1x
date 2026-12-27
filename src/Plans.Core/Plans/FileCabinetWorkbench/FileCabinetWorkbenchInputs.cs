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
        public const string CounterHeight = "counterHeight";
        public const string StationWidth = "stationWidth";
        public const string SawDrop = "sawDrop";
    }

    public static class LayoutOptions
    {
        public const string OneUnit = "one-unit";
        public const string TwoUnitsSaw = "two-units-saw";
    }

    private const decimal Eighth = 0.125m;
    private const string Cabinets = "Your cabinets";
    private const string Station = "Miter saw station";

    private static readonly VisibleWhen WhenStation = new(Keys.Layout, LayoutOptions.TwoUnitsSaw);

    /// <summary>Every size is in eighths, so every cut and mark lands on one (FC-D58).</summary>
    public static InputSchema Schema() => new(
    [
        new NumberInput
        {
            Key = Keys.CabinetWidth, Label = "Cabinet width", Group = Cabinets, Order = 10,
            Help = "Measure one cabinet at its widest point.",
            Unit = NumberUnit.Inches, Min = 12, Max = 18, Step = Eighth, Default = 15,
        },
        new NumberInput
        {
            Key = Keys.CabinetDepth, Label = "Cabinet depth", Group = Cabinets, Order = 20,
            Help = "Back to front, without the drawer pulls.",
            Unit = NumberUnit.Inches, Min = 18, Max = 30, Step = Eighth, Default = 19,
        },
        new NumberInput
        {
            Key = Keys.CabinetHeight, Label = "Cabinet height", Group = Cabinets, Order = 30,
            Help = "Floor to the top of the cabinet.",
            Unit = NumberUnit.Inches, Min = 24, Max = 30, Step = Eighth, Default = 27.5m,
        },
        new NumberInput
        {
            Key = Keys.CabinetsPerUnit, Label = "Cabinets in each box", Group = Cabinets, Order = 40,
            Help = "As many as fit an 8 ft sheet: the plan tells you when yours are too many.",
            Unit = NumberUnit.Count, Min = 1, Max = 7, Step = 1, Default = 3,
        },
        new ChoiceInput
        {
            Key = Keys.Layout, Label = "Layout", Group = "Layout", Order = 50,
            Options = [new(LayoutOptions.OneUnit, "One box"), new(LayoutOptions.TwoUnitsSaw, "With a miter saw")],
            Default = LayoutOptions.TwoUnitsSaw,
        },
        new NumberInput
        {
            Key = Keys.CounterHeight, Label = "Counter height", Group = "Counter", Order = 60,
            Help = "Floor to the top of the counter. The feet make up whatever your cabinets don't.",
            Unit = NumberUnit.Inches, Min = 30, Max = 42, Step = 0.5m, Default = 37,
        },
        new NumberInput
        {
            Key = Keys.StationWidth, Label = "Saw station width", Group = Station, Order = 70,
            Help = "Clear space between the units for the saw, with the shop vac below.", VisibleWhen = WhenStation,
            Unit = NumberUnit.Inches, Min = 24, Max = 36, Step = Eighth, Default = 30,
        },
        new NumberInput
        {
            Key = Keys.SawDrop, Label = "Saw base to table", Group = Station, Order = 80,
            Help = "Measure your saw from the bottom of its base to the top of its table.", VisibleWhen = WhenStation,
            Unit = NumberUnit.Inches, Min = 2, Max = 6, Step = Eighth, Default = 3.75m,
        },
    ]);
}
