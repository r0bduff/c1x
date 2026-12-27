using Plans.Core.Inputs;

namespace Plans.Core.Plans.PowerWall;

/// <summary>The power wall's inputs, exactly as EP-Power-Wall/ST-01 Req 4 lists them (ranges PW-D39).</summary>
public static class PowerWallInputs
{
    public static class Keys
    {
        public const string Slots = "slots";
        public const string SlotPitch = "slotPitch";
        public const string Depth = "depth";
        public const string ToolHeight = "toolHeight";
        public const string ChargerGap = "chargerGap";
        public const string Kit = "kit";
        public const string Chargers = "chargers";
    }

    public static class KitOptions
    {
        public const string Red = "red";
        public const string Yellow = "yellow";
        public const string Teal = "teal";
    }

    private const string Rack = "Rack";
    private const string Gear = "Gear";
    private const string Size = "Rack size";

    public static InputSchema Schema() => new(
    [
        new NumberInput
        {
            Key = Keys.Slots, Label = "Tools", Group = Rack, Order = 10, Help = "One slot per tool.",
            Unit = NumberUnit.Count, Min = 2, Max = 12, Step = 1, Default = 6,
        },
        new NumberInput
        {
            Key = Keys.SlotPitch, Label = "Slot spacing", Group = Rack, Order = 20,
            Help = "Centre to centre. Match your widest tool head.",
            Unit = NumberUnit.Inches, Min = 4, Max = 8, Step = 0.25m, Default = 4.5m,
        },
        new NumberInput
        {
            Key = Keys.Depth, Label = "Depth", Group = Rack, Order = 30, Help = "Front edge to the wall side of the backer.",
            Unit = NumberUnit.Inches, Min = 9.5m, Max = 14, Step = 0.25m, Default = 10,
        },
        new NumberInput
        {
            Key = Keys.ToolHeight, Label = "Tool height", Group = Rack, Order = 40,
            Help = "Clear height above the bottom, under the charger shelf's low front edge.",
            Unit = NumberUnit.Inches, Min = 5, Max = 9, Step = 0.25m, Default = 6,
        },
        new NumberInput
        {
            Key = Keys.ChargerGap, Label = "Charger gap", Group = Rack, Order = 50,
            Help = "Clear height from the charger shelf to the top shelf.",
            Unit = NumberUnit.Inches, Min = 5, Max = 12, Step = 0.25m, Default = 6.5m,
        },
        new ChoiceInput
        {
            Key = Keys.Kit, Label = "Battery kit", Group = Gear, Order = 60, Help = "Pick the kit closest to your packs.",
            Options = [new(KitOptions.Red, "Red 18V kit"), new(KitOptions.Yellow, "Yellow 20V kit"), new(KitOptions.Teal, "Teal 18V kit")],
            Default = KitOptions.Red,
        },
        new NumberInput
        {
            Key = Keys.Chargers, Label = "Chargers", Group = Gear, Order = 70,
            Unit = NumberUnit.Count, Min = 1, Max = 3, Step = 1, Default = 2,
        },
        .. WallInputs.Define(firstStud: 2),
    ]);

    /// <summary>Version 2: plainer labels, no battery kit to choose, the sizes and the wall under More options, and the first stud on an eighth (PW-D53).</summary>
    public static InputSchema SchemaV2() => new(
    [
        .. Schema().Inputs.Where(input => input.Key != Keys.Kit).Select(input => input.Key switch
        {
            Keys.SlotPitch => input with { Group = Size, Label = "Space per tool", Help = "Center to center. Match your widest tool." },
            Keys.Depth => input with { Group = Size, Label = "Rack depth", Help = "Front edge to the back of the rack box." },
            Keys.ToolHeight => input with { Group = Size, Label = "Room for tool heads", Help = "Clear height above the slots, under the charger shelf." },
            Keys.ChargerGap => input with { Group = Size, Label = "Room over the chargers", Help = "Clear height from the charger shelf to the top shelf." },
            WallInputs.StudSpacingKey => (ChoiceInput)input with
            {
                Label = "Wall studs", Help = "Center of one stud to the center of the next.",
                Options = [new("16", "16 in on center"), new("24", "24 in on center")],
            },
            WallInputs.FirstStudKey => (NumberInput)input with
            {
                Label = "First stud", Help = "From the rack's left end to the center of any stud to its right. A rack on one stud is centered on it.", Step = 0.125m,
            },
            WallInputs.FreeWallKey => input with { Label = "Clear wall width", Help = "How much clear wall you have, or leave it blank." },
            _ => input,
        }),
    ], collapsedGroups: ["Wall"]);
}
