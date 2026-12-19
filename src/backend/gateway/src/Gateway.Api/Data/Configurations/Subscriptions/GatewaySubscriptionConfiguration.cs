using Gateway.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gateway.Api.Data.Configurations.Subscriptions;

public sealed class GatewaySubscriptionConfiguration : IEntityTypeConfiguration<GatewaySubscription>
{
    public void Configure(EntityTypeBuilder<GatewaySubscription> builder)
    {
        builder.ToTable("subscriptions");
        builder.HasKey(subscription => subscription.Id);
        builder.Property(subscription => subscription.Name).HasMaxLength(200).IsRequired();
        builder.Property(subscription => subscription.Owner).HasMaxLength(200);
        builder.Property(subscription => subscription.ContactEmail).HasMaxLength(320);
        builder.Property(subscription => subscription.Description).HasMaxLength(2000);
        builder.Property(subscription => subscription.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(subscription => subscription.CreatedBy).HasMaxLength(256);
        builder.Property(subscription => subscription.UpdatedBy).HasMaxLength(256);

        builder.HasMany(subscription => subscription.Apis)
            .WithOne(link => link.Subscription)
            .HasForeignKey(link => link.SubscriptionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(subscription => subscription.Keys)
            .WithOne()
            .HasForeignKey(key => key.SubscriptionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
