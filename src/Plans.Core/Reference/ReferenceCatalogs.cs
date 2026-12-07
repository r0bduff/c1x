using Plans.Core.Inputs;

namespace Plans.Core.Reference;

/// <summary>
/// The catalogs a <see cref="CatalogRefInput"/> may name. Only totes for now: the paper test
/// (M15) defers other catalogs until a plan needs one, and <see cref="IReferenceDataProvider"/>
/// only serves totes. The plan catalog refuses, at startup, a plan that names any other.
/// </summary>
public static class ReferenceCatalogs
{
    /// <summary>Tote models; ids are <see cref="ToteSpec.Id"/>s.</summary>
    public const string Totes = "totes";

    /// <summary>True when the engine can supply options and specs for <paramref name="catalog"/>.</summary>
    public static bool IsSupported(string? catalog) => catalog == Totes;
}
