using Plans.Core.Inputs;
using Plans.Core.Reference;

namespace Plans.Core.Plans.ToteWall;

/// <summary>
/// The tote wall's inputs, exactly as TW-D12 and TW-D13 list them (EP-Tote-Wall/ST-01 Req 4):
/// keys, groups, types, labels, ranges, steps, defaults and when each is shown. The form is
/// built from these; nothing about the tote wall's form lives in the front end.
/// </summary>
/// <remarks>
/// Orders leave gaps (10, 20, …) so a later input can slot in without renumbering; the five
/// custom tote inputs (measurements and rim overhang) sit just after <c>tote</c>, which is what their <c>VisibleWhen</c> needs
/// (an input may only depend on one with a smaller order).
/// </remarks>
public static class ToteWallInputs
{
    /// <summary>The input keys, in one place so the plan and its tests never mistype one.</summary>
    public static class Keys
    {
        public const string Bays = "bays";
        public const string Rows = "rows";
        public const string Gap = "gap";
        public const string Tote = "tote";
        public const string CustomRimWidth = "customRimWidth";
        public const string CustomDepth = "customDepth";
        public const string CustomHeight = "customHeight";
        public const string CustomLipHeight = "customLipHeight";
        public const string CustomRimOverhang = "customRimOverhang";
        public const string RipRails = "ripRails";
        public const string TreatedBottom = "treatedBottom";
        public const string Mounting = "mounting";
        public const string CeilingHeight = "ceilingHeight";
        public const string MaxWidth = "maxWidth";
    }

    /// <summary>The two <see cref="Mounting"/> option values.</summary>
    public static class MountingOptions
    {
        public const string FreeStanding = "freestanding";
        public const string Wall = "wall";
    }

    /// <summary>Tote measurements are measured, not cut, so they use 1/16" steps (TW-D13).</summary>
    private const decimal Sixteenth = 0.0625m;

    private const string CustomToteHelp = "Measure your own tote.";

    private static readonly VisibleWhen WhenCustomTote = new(Keys.Tote, CatalogRefInput.Custom);

    public static readonly NumberInput Bays = new()
    {
        Key = Keys.Bays, Label = "Bays", Group = "Size", Order = 10,
        Unit = NumberUnit.Count, Min = 1, Max = 8, Step = 1, Default = 4,
    };

    public static readonly NumberInput Rows = new()
    {
        Key = Keys.Rows, Label = "Rows", Group = "Size", Order = 20,
        Unit = NumberUnit.Count, Min = 1, Max = 6, Step = 1, Default = 5,
    };

    public static readonly NumberInput Gap = new()
    {
        Key = Keys.Gap, Label = "Gap", Group = "Spacing", Order = 30,
        Help = "Clear space above the bottom stringer, between totes and under the top stringer.",
        Unit = NumberUnit.Inches, Min = 0.5m, Max = 4, Step = 0.25m, Default = 1.5m,
    };

    public static readonly CatalogRefInput Tote = new()
    {
        Key = Keys.Tote, Label = "Tote", Group = "Tote", Order = 40,
        Catalog = ReferenceCatalogs.Totes, AllowCustom = true, Default = "greenmade-27",
    };

    public static readonly NumberInput CustomRimWidth = new()
    {
        Key = Keys.CustomRimWidth, Label = "Rim width", Group = "Tote", Order = 41,
        Help = CustomToteHelp, VisibleWhen = WhenCustomTote,
        Unit = NumberUnit.Inches, Min = 14, Max = 28, Step = Sixteenth, Default = 20.25m,
    };

    public static readonly NumberInput CustomDepth = new()
    {
        Key = Keys.CustomDepth, Label = "Depth", Group = "Tote", Order = 42,
        Help = CustomToteHelp, VisibleWhen = WhenCustomTote,
        Unit = NumberUnit.Inches, Min = 18, Max = 36, Step = Sixteenth, Default = 30,
    };

    public static readonly NumberInput CustomHeight = new()
    {
        Key = Keys.CustomHeight, Label = "Height with lid", Group = "Tote", Order = 43,
        Help = CustomToteHelp, VisibleWhen = WhenCustomTote,
        Unit = NumberUnit.Inches, Min = 8, Max = 24, Step = Sixteenth, Default = 14.5m,
    };

    public static readonly NumberInput CustomLipHeight = new()
    {
        Key = Keys.CustomLipHeight, Label = "Bottom to underside of lip", Group = "Tote", Order = 44,
        Help = CustomToteHelp, VisibleWhen = WhenCustomTote,
        Unit = NumberUnit.Inches, Min = 6, Max = 22, Step = Sixteenth, Default = 12.875m,
    };

    /// <summary>
    /// How far the lip sticks out past the tote's side (TW-D13, ST-03). It sets the rail spacing
    /// (TW-D6), so the user never chooses that spacing and can't make a tote bind.
    /// </summary>
    public static readonly NumberInput CustomRimOverhang = new()
    {
        Key = Keys.CustomRimOverhang, Label = "Rim overhang", Group = "Tote", Order = 45,
        Help = "How far the lip sticks out past the side of the tote, measured just below the lip.",
        VisibleWhen = WhenCustomTote,
        Unit = NumberUnit.Inches, Min = 0.5m, Max = 2, Step = Sixteenth, Default = 1.25m,
    };

    public static readonly BoolInput RipRails = new()
    {
        Key = Keys.RipRails, Label = "Rip rails on a table saw", Group = "Build", Order = 50,
        Help = "Turn off if you don't have a table saw: each rail is a whole 2x4 on edge instead. " +
               "Uses twice the rail lumber.",
        Default = true,
    };

    public static readonly BoolInput TreatedBottom = new()
    {
        Key = Keys.TreatedBottom, Label = "Pressure-treated bottom stringers", Group = "Build", Order = 60,
        Help = "Recommended for garage and basement floors, where concrete holds moisture.",
        Default = true,
    };

    public static readonly ChoiceInput Mounting = new()
    {
        Key = Keys.Mounting, Label = "Mounting", Group = "Room", Order = 70,
        Help = "Free-standing racks get a diagonal brace across the back. " +
               "Screw the rack to the wall instead if it's tall, or you'd rather not brace it.",
        Options =
        [
            new(MountingOptions.FreeStanding, "Free-standing, braced"),
            new(MountingOptions.Wall, "Screwed to the wall"),
        ],
        Default = MountingOptions.FreeStanding,
    };

    public static readonly NumberInput CeilingHeight = new()
    {
        Key = Keys.CeilingHeight, Label = "Max height", Group = "Room", Order = 80,
        Unit = NumberUnit.Inches, Min = 48, Max = 144, Step = 0.5m, Optional = true,
    };

    public static readonly NumberInput MaxWidth = new()
    {
        Key = Keys.MaxWidth, Label = "Max width", Group = "Room", Order = 90,
        Unit = NumberUnit.Inches, Min = 24, Max = 240, Step = 0.5m, Optional = true,
    };

    /// <summary>Every input, in form order.</summary>
    public static InputSchema Schema() =>
        new([Bays, Rows, Gap, Tote, CustomRimWidth, CustomDepth, CustomHeight, CustomLipHeight,
            CustomRimOverhang, RipRails, TreatedBottom, Mounting, CeilingHeight, MaxWidth], collapsedGroups: ["Build"]);
}
