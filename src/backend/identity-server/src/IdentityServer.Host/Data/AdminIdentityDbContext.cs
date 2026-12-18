using Blogopedia.Contracts.Constants;
using IdentityServer.Host.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace IdentityServer.Host.Data;

public sealed class AdminIdentityDbContext(DbContextOptions<AdminIdentityDbContext> options)
    : IdentityDbContext<AdminUser, AdminRole, string>(options)
{
    public DbSet<Permission> Permissions => Set<Permission>();

    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AdminUser>(entity =>
        {
            entity.Property(user => user.TwoFactorChannel)
                .HasMaxLength(32)
                .HasDefaultValue(AdminSecurityChannels.Email);
        });

        builder.Entity<Permission>(entity =>
        {
            entity.HasKey(permission => permission.Id);
            entity.HasIndex(permission => permission.Name).IsUnique();
            entity.Property(permission => permission.Name).HasMaxLength(128);
            entity.Property(permission => permission.Category).HasMaxLength(64);
        });

        builder.Entity<RolePermission>(entity =>
        {
            entity.HasKey(map => new { map.RoleId, map.PermissionId });
            entity.HasOne(map => map.Role)
                .WithMany()
                .HasForeignKey(map => map.RoleId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(map => map.Permission)
                .WithMany()
                .HasForeignKey(map => map.PermissionId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
