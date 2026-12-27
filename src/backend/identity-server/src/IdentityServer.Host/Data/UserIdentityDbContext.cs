using Blogopedia.Contracts.Constants;
using IdentityServer.Host.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace IdentityServer.Host.Data;

public sealed class UserIdentityDbContext(DbContextOptions<UserIdentityDbContext> options)
    : IdentityDbContext<UserUser, UserRole, string>(options)
{
    public DbSet<Permission> Permissions => Set<Permission>();

    public DbSet<UserRolePermission> RolePermissions => Set<UserRolePermission>();

    public DbSet<AuthorApplication> AuthorApplications => Set<AuthorApplication>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<UserUser>(entity =>
        {
            entity.Property(user => user.DisplayName).HasMaxLength(60);
            entity.Property(user => user.AccountStatus).HasMaxLength(32);
            entity.Property(user => user.AccountType).HasMaxLength(16);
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

        builder.Entity<UserRolePermission>(entity =>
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

        builder.Entity<AuthorApplication>(entity =>
        {
            entity.HasKey(application => application.ApplicationId);
            entity.HasIndex(application => application.UserId);
            entity.Property(application => application.UserId).HasMaxLength(450);
            entity.Property(application => application.Email).HasMaxLength(256);
            entity.Property(application => application.DisplayName).HasMaxLength(60);
            entity.Property(application => application.Source).HasMaxLength(32);
            entity.Property(application => application.Status).HasMaxLength(32);
            entity.Property(application => application.Motivation).HasMaxLength(1000);
            entity.Property(application => application.PortfolioUrl).HasMaxLength(512);
            entity.Property(application => application.RejectionReason).HasMaxLength(500);
        });
    }
}
