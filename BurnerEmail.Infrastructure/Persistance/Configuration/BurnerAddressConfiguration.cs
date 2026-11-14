using BurnerEmail.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BurnerEmail.Infrastructure.Persistence.Configurations;

public sealed class BurnerAddressConfiguration : IEntityTypeConfiguration<BurnerAddress>
{
    public void Configure(EntityTypeBuilder<BurnerAddress> builder)
    {
        builder.ToTable("burner_address");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.UserId)
            .IsRequired();

        builder.Property(x => x.LocalPart)
            .HasMaxLength(128)
            .IsRequired();

        builder.Property(x => x.Domain)
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(x => x.CreatedAtUtc)
            .IsRequired();

        builder.Property(x => x.ExpiresAtUtc);

        builder.Property(x => x.DeletedAtUtc).HasColumnName("deleted_at_utc");

        builder.HasIndex(x => new
        {
            x.LocalPart,
            x.Domain
        })
        .IsUnique()
        .HasFilter("[deleted_at_utc] IS NULL");

        builder.HasIndex(x => new
        {
            x.UserId,
            x.Status
        });

        builder.HasIndex(x => x.UserId);
    }
}