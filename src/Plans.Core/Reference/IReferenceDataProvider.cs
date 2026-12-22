namespace Plans.Core.Reference;

/// <summary>
/// Where the configure pipeline gets reference data (ST-05 Req 3). Core only declares it; the
/// database implementation lives in Plans.Data (ST-07), so Core never touches EF.
/// </summary>
/// <remarks>
/// Synchronous on purpose: reference rows only change through a migration, i.e. a new release
/// and a restart, so an implementation can load them once and serve them from memory (ST-07
/// Req 9). That keeps the pipeline a plain, deterministic function.
/// </remarks>
public interface IReferenceDataProvider
{
    /// <summary>Totes a user can pick now (retired ones excluded).</summary>
    IReadOnlyList<ToteSpec> ActiveTotes();

    /// <summary>A tote by id, retired ones included (PE-D12); null when there is no such id.</summary>
    ToteSpec? ToteById(string id);

    /// <summary>Stock that is currently offered (retired ones excluded).</summary>
    IReadOnlyList<StockSpec> ActiveStock();

    /// <summary>A stock by id, retired ones included; null when there is no such id.</summary>
    StockSpec? StockById(string id);

    /// <summary>A purchased item (screws, bolts) by its hardware code; null when the catalog has none (CR-25). Default: none.</summary>
    HardwareSpec? HardwareById(string code) => null;

    /// <summary>A fixed tool by id, or null when the catalog has no such tool.</summary>
    ToolSpec? ToolById(string id) => null;
}
