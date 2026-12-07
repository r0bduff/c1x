namespace Plans.Data.Reference;

/// <summary>
/// Marks a reference-data row (tote, lumber stock, stock length). These rows are immutable once
/// seeded (PE-D12): <see cref="PlansDbContext"/> refuses to save an update or delete of one.
/// </summary>
public interface IReferenceRow;
