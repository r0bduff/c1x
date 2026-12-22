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

        purchase.HasIndex(p => p.OrderNumber).IsUnique().HasDatabaseName("ix_purchases_order_number");
        purchase.HasIndex(p => p.StripeSessionId).IsUnique().HasDatabaseName("ix_purchases_stripe_session_id");
        purchase.HasIndex(p => p.PersonId).HasDatabaseName("ix_purchases_person_id");
        purchase.HasOne<Person>().WithMany().HasForeignKey(p => p.PersonId)
            .OnDelete(DeleteBehavior.SetNull).HasConstraintName("fk_purchases_people");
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
        link.Property(l => l.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        link.Property(l => l.RevokedAt).HasColumnName("revoked_at");
        link.Property(l => l.WrongTries).HasColumnName("wrong_tries").HasDefaultValue(0);
        link.Property(l => l.LockedUntil).HasColumnName("locked_until");

        link.HasIndex(l => l.TokenHash).IsUnique().HasDatabaseName("ix_links_token_hash");
        link.HasIndex(l => l.PersonId).HasDatabaseName("ix_links_person_id");
        link.HasIndex(l => l.PurchaseId).HasDatabaseName("ix_links_purchase_id");
        link.HasOne<Person>().WithMany().HasForeignKey(l => l.PersonId)
            .OnDelete(DeleteBehavior.Cascade).HasConstraintName("fk_links_people");
        link.HasOne<Purchase>().WithMany().HasForeignKey(l => l.PurchaseId)
            .OnDelete(DeleteBehavior.Cascade).HasConstraintName("fk_links_purchases");
    }
}
