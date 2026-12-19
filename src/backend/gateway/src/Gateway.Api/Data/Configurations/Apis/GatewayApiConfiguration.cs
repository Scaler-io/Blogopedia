using Gateway.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gateway.Api.Data.Configurations.Apis;

public sealed class GatewayApiConfiguration : IEntityTypeConfiguration<GatewayApi>
{
    public void Configure(EntityTypeBuilder<GatewayApi> builder)
    {
        builder.ToTable("apis");
        builder.HasKey(api => api.Id);
        builder.Property(api => api.Name).HasMaxLength(200).IsRequired();
        builder.Property(api => api.Slug).HasMaxLength(100).IsRequired();
        builder.HasIndex(api => api.Slug).IsUnique();
        builder.Property(api => api.Description).HasMaxLength(2000);
        builder.Property(api => api.OpenApiUrl).HasMaxLength(2048);
        builder.Property(api => api.BasePath).HasMaxLength(500);
        builder.Property(api => api.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(api => api.CreatedBy).HasMaxLength(256);
        builder.Property(api => api.UpdatedBy).HasMaxLength(256);
        builder.Property(api => api.RowVersion).IsRowVersion().HasColumnName("xmin");

        builder.HasMany(api => api.Routes)
            .WithOne(route => route.Api)
            .HasForeignKey(route => route.ApiId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(api => api.Clusters)
            .WithOne(cluster => cluster.Api)
            .HasForeignKey(cluster => cluster.ApiId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
