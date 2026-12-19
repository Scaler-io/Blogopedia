using Gateway.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gateway.Api.Data.Configurations.Subscriptions;

public sealed class GatewaySubscriptionApiConfiguration : IEntityTypeConfiguration<GatewaySubscriptionApi>
{
    public void Configure(EntityTypeBuilder<GatewaySubscriptionApi> builder)
    {
        builder.ToTable("subscription_apis");
        builder.HasKey(link => new { link.SubscriptionId, link.ApiId });
        builder.HasOne(link => link.Api)
            .WithMany(api => api.Subscriptions)
            .HasForeignKey(link => link.ApiId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
