using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Plans.Data.Reference;

/// <summary>Maps <see cref="ToteModel"/> to the <c>tote_models</c> table (ST-07 Req 2) and seeds it (Req 4).</summary>
internal sealed class ToteModelConfiguration : IEntityTypeConfiguration<ToteModel>
{
    public void Configure(EntityTypeBuilder<ToteModel> tote)
    {
        tote.ToTable("tote_models");
        tote.HasKey(t => t.Id).HasName("pk_tote_models");

        tote.Property(t => t.Id).HasColumnName("id");
        tote.Property(t => t.Brand).HasColumnName("brand");
        tote.Property(t => t.Model).HasColumnName("model");
        tote.Property(t => t.Store).HasColumnName("store");
        tote.Property(t => t.NominalGallons).HasColumnName("nominal_gallons").HasColumnType("numeric(6,2)");
        tote.Property(t => t.RimWidth).HasColumnName("rim_width").HasColumnType(Columns.Inches);
        tote.Property(t => t.Depth).HasColumnName("depth").HasColumnType(Columns.Inches);
        tote.Property(t => t.HeightWithLid).HasColumnName("height_with_lid").HasColumnType(Columns.Inches);
        tote.Property(t => t.LipHeight).HasColumnName("lip_height").HasColumnType(Columns.Inches);
        tote.Property(t => t.RimThickness).HasColumnName("rim_thickness").HasColumnType(Columns.Inches);
        tote.Property(t => t.Verified).HasColumnName("verified");
        tote.Property(t => t.VerifiedBy).HasColumnName("verified_by");
        tote.Property(t => t.VerifiedOn).HasColumnName("verified_on");
        tote.Property(t => t.SourceNote).HasColumnName("source_note");
        tote.Property(t => t.Retired).HasColumnName("retired").HasDefaultValue(false);
        tote.Property(t => t.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");

        tote.HasData(ReferenceSeed.Totes);
    }
}

/// <summary>Shared column types.</summary>
internal static class Columns
{
    /// <summary>A length in decimal inches: up to 9999.9999, to 1/10000".</summary>
    public const string Inches = "numeric(8,4)";

    /// <summary>A stock's real thickness: one more place, so 23/32 (0.71875) is stored exactly (CR-23).</summary>
    public const string Thickness = "numeric(9,5)";
}
