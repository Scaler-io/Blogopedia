using Gateway.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gateway.Api.Data.Configurations.Subscriptions;

public sealed class GatewaySubscriptionKeyConfiguration : IEntityTypeConfiguration<GatewaySubscriptionKey>
{
    public void Configure(EntityTypeBuilder<GatewaySubscriptionKey> builder)
    {
        builder.ToTable("subscription_keys");
        builder.HasKey(key => key.Id);
        builder.Property(key => key.Slot).HasConversion<string>().HasMaxLength(20);
        builder.Property(key => key.KeyHash).HasMaxLength(64).IsRequired();
        builder.HasIndex(key => key.KeyHash).IsUnique();
        builder.Property(key => key.KeyHint).HasMaxLength(8).IsRequired();
        builder.HasIndex(key => new { key.SubscriptionId, key.Slot });
    }
}
