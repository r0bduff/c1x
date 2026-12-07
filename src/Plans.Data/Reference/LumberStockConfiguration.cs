using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Plans.Data.Reference;

/// <summary>Maps <see cref="LumberStock"/> to <c>lumber_stock</c> (ST-07 Req 2) and seeds it (Req 4).</summary>
internal sealed class LumberStockConfiguration : IEntityTypeConfiguration<LumberStock>
{
    public void Configure(EntityTypeBuilder<LumberStock> stock)
    {
        stock.ToTable("lumber_stock");
        stock.HasKey(s => s.Id).HasName("pk_lumber_stock");

        stock.Property(s => s.Id).HasColumnName("id");
        stock.Property(s => s.DisplayName).HasColumnName("display_name");
        stock.Property(s => s.ActualThickness).HasColumnName("actual_thickness").HasColumnType(Columns.Inches);
        stock.Property(s => s.ActualWidth).HasColumnName("actual_width").HasColumnType(Columns.Inches);
        stock.Property(s => s.Treated).HasColumnName("treated");
        stock.Property(s => s.Retired).HasColumnName("retired").HasDefaultValue(false);
        stock.Property(s => s.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");

        stock.HasMany(s => s.Lengths)
            .WithOne()
            .HasForeignKey(l => l.StockId)
            .HasConstraintName("fk_lumber_stock_lengths_lumber_stock_stock_id")
            .OnDelete(DeleteBehavior.Restrict); // rows are never deleted (PE-D12)
        stock.Navigation(s => s.Lengths).HasField("_lengths").UsePropertyAccessMode(PropertyAccessMode.Field);

        stock.HasData(ReferenceSeed.Stock);
    }
}

/// <summary>Maps <see cref="LumberStockLength"/> to <c>lumber_stock_lengths</c> (ST-07 Req 2) and seeds it.</summary>
internal sealed class LumberStockLengthConfiguration : IEntityTypeConfiguration<LumberStockLength>
{
    public void Configure(EntityTypeBuilder<LumberStockLength> length)
    {
        length.ToTable("lumber_stock_lengths");
        length.HasKey(l => new { l.StockId, l.Length }).HasName("pk_lumber_stock_lengths");

        length.Property(l => l.StockId).HasColumnName("stock_id");
        length.Property(l => l.Length).HasColumnName("length").HasColumnType(Columns.Inches);

        length.HasData(ReferenceSeed.StockLengths);
    }
}
