using MediaService.Domain.Entities.Media;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediaService.Infrastructure.Persistence.Configurations.Media;

public sealed class MediaAssetConfiguration : IEntityTypeConfiguration<MediaAsset>
{
    public void Configure(EntityTypeBuilder<MediaAsset> builder)
    {
        builder.ToTable("media_assets");
        builder.HasKey(asset => asset.Id);
        builder.Property(asset => asset.OwnerId).HasMaxLength(128).IsRequired();
        builder.Property(asset => asset.OwnerTenant).HasMaxLength(16).IsRequired();
        builder.Property(asset => asset.Kind).HasMaxLength(32).IsRequired();
        builder.Property(asset => asset.FileName).HasMaxLength(260).IsRequired();
        builder.Property(asset => asset.ContentType).HasMaxLength(128).IsRequired();
        builder.Property(asset => asset.Status).HasMaxLength(32).IsRequired();
        builder.Property(asset => asset.OriginalBlobName).HasMaxLength(260).IsRequired();
        builder.Property(asset => asset.ThumbnailBlobName).HasMaxLength(260);
        builder.Property(asset => asset.CoverBlobName).HasMaxLength(260);
        builder.Property(asset => asset.AvatarBlobName).HasMaxLength(260);
        builder.Property(asset => asset.FailureReason).HasMaxLength(500);
        builder.HasIndex(asset => new { asset.OwnerId, asset.Status });
        builder.HasIndex(asset => asset.Status);
        builder.Ignore(asset => asset.CanComplete);
        builder.Ignore(asset => asset.IsReady);
    }
}
