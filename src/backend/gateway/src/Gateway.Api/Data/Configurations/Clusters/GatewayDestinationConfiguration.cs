using Gateway.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gateway.Api.Data.Configurations.Clusters;

public sealed class GatewayDestinationConfiguration : IEntityTypeConfiguration<GatewayDestination>
{
    public void Configure(EntityTypeBuilder<GatewayDestination> builder)
    {
        builder.ToTable("cluster_destinations");
        builder.HasKey(destination => destination.Id);
        builder.Property(destination => destination.Name).HasMaxLength(200).IsRequired();
        builder.Property(destination => destination.Address).HasMaxLength(2048).IsRequired();
        builder.Property(destination => destination.Health).HasMaxLength(2048);
        builder.Property(destination => destination.Host).HasMaxLength(500);
        builder.Property(destination => destination.Metadata).HasJsonColumn();
        builder.HasIndex(destination => new { destination.GatewayClusterId, destination.Name }).IsUnique();
    }
}
