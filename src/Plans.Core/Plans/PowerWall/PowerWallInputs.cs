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
        public const string Chargers = "chargers";
    }

    private const string Rack = "Rack";
    private const string Gear = "Gear";
    private const string Size = "Rack size";

    /// <summary>The sizes and the wall sit under More options (PW-D53).</summary>
    public static InputSchema Schema() => new(
    [
        new NumberInput
        {
            Key = Keys.Slots, Label = "Tools", Group = Rack, Order = 10, Help = "One slot per tool.",
            Unit = NumberUnit.Count, Min = 2, Max = 12, Step = 1, Default = 6,
        },
        new NumberInput
        {
            Key = Keys.SlotPitch, Label = "Space per tool", Group = Size, Order = 20,
            Help = "Center to center. Match your widest tool.",
            Unit = NumberUnit.Inches, Min = 4, Max = 8, Step = 0.25m, Default = 4.5m,
        },
        new NumberInput
        {
            Key = Keys.Depth, Label = "Rack depth", Group = Size, Order = 30, Help = "Front edge to the back of the rack box.",
            Unit = NumberUnit.Inches, Min = 9.5m, Max = 14, Step = 0.25m, Default = 10,
        },
        new NumberInput
        {
            Key = Keys.ToolHeight, Label = "Room for tool heads", Group = Size, Order = 40,
            Help = "Clear height above the slots, under the charger shelf.",
            Unit = NumberUnit.Inches, Min = 5, Max = 9, Step = 0.25m, Default = 6,
        },
        new NumberInput
        {
            Key = Keys.ChargerGap, Label = "Room over the chargers", Group = Size, Order = 50,
            Help = "Clear height from the charger shelf to the top shelf.",
            Unit = NumberUnit.Inches, Min = 5, Max = 12, Step = 0.25m, Default = 6.5m,
        },
        new NumberInput
        {
            Key = Keys.Chargers, Label = "Chargers", Group = Gear, Order = 70,
            Unit = NumberUnit.Count, Min = 1, Max = 3, Step = 1, Default = 2,
        },
        .. WallInputs.Define(firstStud: 2).Select(input => input.Key switch
        {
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
