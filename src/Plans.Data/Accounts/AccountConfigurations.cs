using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Plans.Data.Accounts;

// The people, devices, purchases and links tables (EP-Paid-Plans/ST-01 Req 1).

internal sealed class PersonConfiguration : IEntityTypeConfiguration<Person>
{
    public void Configure(EntityTypeBuilder<Person> person)
    {
        person.ToTable("people");
        person.HasKey(p => p.Id).HasName("pk_people");

        person.Property(p => p.Id).HasColumnName("id");
        person.Property(p => p.Email).HasColumnName("email").HasMaxLength(People.MaxEmailLength);
        person.Property(p => p.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");

        person.HasIndex(p => p.Email).IsUnique().HasDatabaseName("ix_people_email");
    }
}

internal sealed class DeviceConfiguration : IEntityTypeConfiguration<Device>
{
    public void Configure(EntityTypeBuilder<Device> device)
    {
        device.ToTable("devices");
        device.HasKey(d => d.Id).HasName("pk_devices");

        device.Property(d => d.Id).HasColumnName("id");
        device.Property(d => d.KeyHash).HasColumnName("key_hash");
        device.Property(d => d.PersonId).HasColumnName("person_id");
        device.Property(d => d.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        device.Property(d => d.LastSeenAt).HasColumnName("last_seen_at").HasDefaultValueSql("now()");

        device.HasIndex(d => d.KeyHash).IsUnique().HasDatabaseName("ix_devices_key_hash");
        device.HasIndex(d => d.PersonId).HasDatabaseName("ix_devices_person_id");
        device.HasOne<Person>().WithMany().HasForeignKey(d => d.PersonId)
            .OnDelete(DeleteBehavior.Cascade).HasConstraintName("fk_devices_people");
    }
}

internal sealed class PurchaseConfiguration : IEntityTypeConfiguration<Purchase>
{
    public void Configure(EntityTypeBuilder<Purchase> purchase)
    {
        purchase.ToTable("purchases");
        purchase.HasKey(p => p.Id).HasName("pk_purchases");

        purchase.Property(p => p.Id).HasColumnName("id");
        purchase.Property(p => p.OrderNumber).HasColumnName("order_number");
        purchase.Property(p => p.PersonId).HasColumnName("person_id");
        purchase.Property(p => p.PlanId).HasColumnName("plan_id");
        purchase.Property(p => p.Email).HasColumnName("email");
        purchase.Property(p => p.AmountCents).HasColumnName("amount_cents");
        purchase.Property(p => p.Currency).HasColumnName("currency");
        purchase.Property(p => p.StripeSessionId).HasColumnName("stripe_session_id");
        purchase.Property(p => p.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        purchase.Property(p => p.RefundedAt).HasColumnName("refunded_at");
        purchase.Property(p => p.PaymentFailedAt).HasColumnName("payment_failed_at");

        // One order can hold several plans (PA-D34): they share its number and its checkout.
        purchase.HasIndex(p => new { p.OrderNumber, p.PlanId }).IsUnique().HasDatabaseName("ix_purchases_order_plan");
        purchase.HasIndex(p => new { p.StripeSessionId, p.PlanId }).IsUnique().HasDatabaseName("ix_purchases_session_plan");
        purchase.HasIndex(p => p.PersonId).HasDatabaseName("ix_purchases_person_id");
        purchase.HasOne<Person>().WithMany().HasForeignKey(p => p.PersonId)
            .OnDelete(DeleteBehavior.SetNull).HasConstraintName("fk_purchases_people");
    }
}

internal sealed class DevicePurchaseConfiguration : IEntityTypeConfiguration<DevicePurchase>
{
    public void Configure(EntityTypeBuilder<DevicePurchase> grant)
    {
        grant.ToTable("device_purchases");
        grant.HasKey(g => new { g.DeviceId, g.PurchaseId }).HasName("pk_device_purchases");

        grant.Property(g => g.DeviceId).HasColumnName("device_id");
        grant.Property(g => g.PurchaseId).HasColumnName("purchase_id");

        grant.HasIndex(g => g.PurchaseId).HasDatabaseName("ix_device_purchases_purchase_id");
        grant.HasOne<Device>().WithMany().HasForeignKey(g => g.DeviceId)
            .OnDelete(DeleteBehavior.Cascade).HasConstraintName("fk_device_purchases_devices");
        grant.HasOne<Purchase>().WithMany().HasForeignKey(g => g.PurchaseId)
            .OnDelete(DeleteBehavior.Cascade).HasConstraintName("fk_device_purchases_purchases");
    }
}

internal sealed class LinkConfiguration : IEntityTypeConfiguration<Link>
{
    public void Configure(EntityTypeBuilder<Link> link)
    {
        link.ToTable("links");
        link.HasKey(l => l.Id).HasName("pk_links");

        link.Property(l => l.Id).HasColumnName("id");
        link.Property(l => l.TokenHash).HasColumnName("token_hash");
        link.Property(l => l.PersonId).HasColumnName("person_id");
        link.Property(l => l.PurchaseId).HasColumnName("purchase_id");
        link.Property(l => l.BuildId).HasColumnName("build_id");
        link.Property(l => l.WrongAttemptTimes).HasColumnName("wrong_attempt_times").HasDefaultValueSql("'{}'::timestamptz[]");
        link.Property(l => l.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        link.Property(l => l.RevokedAt).HasColumnName("revoked_at");
        link.Property(l => l.WrongTries).HasColumnName("wrong_tries").HasDefaultValue(0);
        link.Property(l => l.LockedUntil).HasColumnName("locked_until");

        link.HasIndex(l => l.TokenHash).IsUnique().HasDatabaseName("ix_links_token_hash");
        link.HasIndex(l => l.PersonId).HasDatabaseName("ix_links_person_id");
        link.HasIndex(l => l.PurchaseId).HasDatabaseName("ix_links_purchase_id");
        link.HasIndex(l => l.BuildId).HasDatabaseName("ix_links_build_id");
        link.HasOne<SavedBuild>().WithMany().HasForeignKey(l => l.BuildId)
            .OnDelete(DeleteBehavior.Cascade).HasConstraintName("fk_links_builds");
        link.HasOne<Person>().WithMany().HasForeignKey(l => l.PersonId)
            .OnDelete(DeleteBehavior.Cascade).HasConstraintName("fk_links_people");
        link.HasOne<Purchase>().WithMany().HasForeignKey(l => l.PurchaseId)
            .OnDelete(DeleteBehavior.Cascade).HasConstraintName("fk_links_purchases");
    }
}

internal sealed class SharedBuildConfiguration : IEntityTypeConfiguration<SharedBuild>
{
    public void Configure(EntityTypeBuilder<SharedBuild> shared)
    {
        shared.ToTable("shared_builds");
        shared.HasKey(s => s.Id).HasName("pk_shared_builds");

        shared.Property(s => s.Id).HasColumnName("id");
        shared.Property(s => s.PersonId).HasColumnName("person_id");
        shared.Property(s => s.PlanId).HasColumnName("plan_id");
        shared.Property(s => s.Code).HasColumnName("code");
        shared.Property(s => s.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        shared.Property(s => s.SentAt).HasColumnName("sent_at");

        shared.HasIndex(s => new { s.PersonId, s.PlanId }).IsUnique().HasDatabaseName("ix_shared_builds_person_plan");
        shared.HasOne<Person>().WithMany().HasForeignKey(s => s.PersonId)
            .OnDelete(DeleteBehavior.Cascade).HasConstraintName("fk_shared_builds_people");
    }
}

internal sealed class SavedBuildConfiguration : IEntityTypeConfiguration<SavedBuild>
{
    public void Configure(EntityTypeBuilder<SavedBuild> build)
    {
        build.ToTable("builds");
        build.HasKey(b => b.Id).HasName("pk_builds");
        build.Property(b => b.Id).HasColumnName("id").HasMaxLength(8);
        build.Property(b => b.PersonId).HasColumnName("person_id");
        build.Property(b => b.DeviceId).HasColumnName("device_id");
        build.Property(b => b.PlanId).HasColumnName("plan_id");
        build.Property(b => b.Version).HasColumnName("version");
        build.Property(b => b.Query).HasColumnName("query");
        build.Property(b => b.QueryHash).HasColumnName("query_hash");
        build.Property(b => b.Progress).HasColumnName("progress").HasColumnType("jsonb");
        build.Property(b => b.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        build.Property(b => b.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");

        build.Property(b => b.Revision).HasColumnName("revision").HasDefaultValue(0);
        build.Property(b => b.Hidden).HasColumnName("hidden").HasDefaultValue(false);
        build.HasQueryFilter(b => !b.Hidden);
        // One build per person per plan (PA-D30).
        build.HasIndex(b => new { b.PersonId, b.PlanId }).IsUnique().HasFilter("NOT hidden").HasDatabaseName("ix_builds_person_plan");
        build.HasIndex(b => b.DeviceId).HasDatabaseName("ix_builds_device_id");
        build.HasOne<Person>().WithMany().HasForeignKey(b => b.PersonId)
            .OnDelete(DeleteBehavior.Cascade).HasConstraintName("fk_builds_people");
        build.HasOne<Device>().WithMany().HasForeignKey(b => b.DeviceId)
            .OnDelete(DeleteBehavior.SetNull).HasConstraintName("fk_builds_devices");
    }
}
