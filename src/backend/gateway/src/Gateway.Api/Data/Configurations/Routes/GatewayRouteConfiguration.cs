using Gateway.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gateway.Api.Data.Configurations.Routes;

public sealed class GatewayRouteConfiguration : IEntityTypeConfiguration<GatewayRoute>
{
    public void Configure(EntityTypeBuilder<GatewayRoute> builder)
    {
        builder.ToTable("routes");
        builder.HasKey(route => route.Id);
        builder.Property(route => route.RouteId).HasMaxLength(200).IsRequired();
        builder.HasIndex(route => route.RouteId).IsUnique();
        builder.Property(route => route.Match).HasJsonColumn().IsRequired();
        builder.Property(route => route.AuthorizationPolicy).HasMaxLength(500);
        builder.Property(route => route.CorsPolicy).HasMaxLength(100);
        builder.Property(route => route.RateLimiterPolicy).HasMaxLength(100);
        builder.Property(route => route.TimeoutPolicy).HasMaxLength(100);
        builder.Property(route => route.OutputCachePolicy).HasMaxLength(100);
        builder.Property(route => route.Transforms).HasJsonColumn();
        builder.Property(route => route.Metadata).HasJsonColumn();
        builder.Property(route => route.CreatedBy).HasMaxLength(256);
        builder.Property(route => route.UpdatedBy).HasMaxLength(256);
    }
}
