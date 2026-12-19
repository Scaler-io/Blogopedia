using Gateway.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gateway.Api.Data.Configurations.Clusters;

public sealed class GatewayClusterConfiguration : IEntityTypeConfiguration<GatewayCluster>
{
    public void Configure(EntityTypeBuilder<GatewayCluster> builder)
    {
        builder.ToTable("clusters");
        builder.HasKey(cluster => cluster.Id);
        builder.Property(cluster => cluster.ClusterId).HasMaxLength(200).IsRequired();
        builder.HasIndex(cluster => cluster.ClusterId).IsUnique();
        builder.Property(cluster => cluster.LoadBalancingPolicy).HasMaxLength(100);
        builder.Property(cluster => cluster.SessionAffinity).HasJsonColumn();
        builder.Property(cluster => cluster.HealthCheck).HasJsonColumn();
        builder.Property(cluster => cluster.HttpClient).HasJsonColumn();
        builder.Property(cluster => cluster.HttpRequest).HasJsonColumn();
        builder.Property(cluster => cluster.Metadata).HasJsonColumn();
        builder.Property(cluster => cluster.CreatedBy).HasMaxLength(256);
        builder.Property(cluster => cluster.UpdatedBy).HasMaxLength(256);

        builder.HasMany(cluster => cluster.Destinations)
            .WithOne()
            .HasForeignKey(destination => destination.GatewayClusterId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(cluster => cluster.Routes)
            .WithOne(route => route.Cluster)
            .HasForeignKey(route => route.GatewayClusterId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
