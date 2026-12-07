using Plans.Core.Inputs;

namespace Plans.Core.Tests.Inputs;

/// <summary>
/// A tote-wall-like schema using every input type, for the ST-04 tests. Not the real tote
/// wall schema (that's EP-Tote-Wall/ST-01); values are chosen to make the ACs easy to read.
/// </summary>
internal static class SampleSchema
{
    public static readonly NumberInput Bays = new()
    {
        Key = "bays", Label = "Bays", Group = "Size", Order = 10,
        Unit = NumberUnit.Count, Min = 1, Max = 8, Step = 1, Default = 5,
    };

    public static readonly NumberInput Gap = new()
    {
        Key = "gap", Label = "Gap", Group = "Spacing", Order = 20,
        Unit = NumberUnit.Inches, Min = 0, Max = 3, Step = 0.25m, Default = 0.75m,
    };

    public static readonly CatalogRefInput Tote = new()
    {
        Key = "tote", Label = "Tote", Group = "Tote", Order = 30,
        Catalog = "totes", AllowCustom = true, Default = "greenmade-27",
    };

    public static readonly NumberInput CustomDepth = new()
    {
        Key = "customDepth", Label = "Depth", Group = "Tote", Order = 31,
        VisibleWhen = new VisibleWhen("tote", CatalogRefInput.Custom),
        Unit = NumberUnit.Inches, Min = 12, Max = 36, Step = 0.25m, Default = 30,
    };

    public static readonly NumberInput CustomHeight = new()
    {
        Key = "customHeight", Label = "Height with lid", Group = "Tote", Order = 32,
        VisibleWhen = new VisibleWhen("tote", CatalogRefInput.Custom),
        Unit = NumberUnit.Inches, Min = 6, Max = 24, Step = 0.25m, Default = 14.5m,
    };

    public static readonly BoolInput RipRails = new()
    {
        Key = "ripRails", Label = "Rip rails", Group = "Build", Order = 40, Default = true,
    };

    public static readonly ChoiceInput Finish = new()
    {
        Key = "finish", Label = "Finish", Group = "Build", Order = 50,
        Options = [new("natural", "Natural"), new("painted", "Painted")], Default = "natural",
    };

    public static readonly NumberInput CeilingHeight = new()
    {
        Key = "ceilingHeight", Label = "Ceiling height", Group = "Room", Order = 60,
        Unit = NumberUnit.Inches, Min = 48, Max = 192, Step = 0.5m, Optional = true,
    };

    public static readonly RepeatingGroupInput Drawers = new()
    {
        Key = "drawers", Label = "Drawers", Group = "Drawers", Order = 70,
        MinItems = 1, MaxItems = 3, DefaultItems = 2,
        Items =
        [
            new NumberInput
            {
                Key = "height", Label = "Height", Group = "Drawers", Order = 1,
                Unit = NumberUnit.Inches, Min = 2, Max = 12, Step = 0.25m, Default = 4,
            },
            new BoolInput { Key = "divided", Label = "Divided", Group = "Drawers", Order = 2, Default = false },
            new NumberInput
            {
                Key = "dividers", Label = "Dividers", Group = "Drawers", Order = 3,
                VisibleWhen = new VisibleWhen("divided", "true"),
                Unit = NumberUnit.Count, Min = 1, Max = 4, Step = 1, Default = 2,
            },
        ],
    };

    /// <summary>Declared out of Order on purpose: the schema sorts by Order.</summary>
    public static InputSchema Create() =>
        new([Gap, Bays, Tote, CustomDepth, CustomHeight, RipRails, Finish, CeilingHeight, Drawers]);

    public static readonly CatalogOptions Catalogs = new(new Dictionary<string, IEnumerable<string>>
    {
        ["totes"] = ["greenmade-27", "hdx-27"],
    });

    public static RawInputs Raw(params (string Key, string Value)[] values) =>
        new() { Values = values.ToDictionary(v => v.Key, v => v.Value) };

    public static NormalizationResult Normalize(RawInputs raw) =>
        InputNormalizer.Normalize(Create(), raw, Catalogs);

    public static NormalizationResult Normalize(params (string Key, string Value)[] values) =>
        Normalize(Raw(values));

    public static IReadOnlyList<IReadOnlyDictionary<string, string>> Items(params Dictionary<string, string>[] items) => items;
}
