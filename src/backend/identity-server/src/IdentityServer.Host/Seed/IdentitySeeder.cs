using Blogopedia.Contracts.Constants;
using Blogopedia.Observability;
using Duende.IdentityServer.EntityFramework.DbContexts;
using Duende.IdentityServer.EntityFramework.Mappers;
using IdentityServer.Host.Configuration;
using IdentityServer.Host.Data;
using IdentityServer.Host.Identity;
using IdentityServer.Host.Telemetry;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace IdentityServer.Host.Seed;

public sealed class IdentitySeeder(
    ConfigurationDbContext configurationDb,
    PersistedGrantDbContext operationalDb,
    IdentityDataProtectionDbContext dataProtectionDb,
    AdminIdentityDbContext adminDb,
    UserIdentityDbContext userDb,
    UserManager<AdminUser> userManager,
    RoleManager<AdminRole> roleManager,
    RoleManager<UserRole> userRoleManager,
    IdentityClientOptions clientOptions,
    IdentitySeedOptions seedOptions,
    Serilog.ILogger logger)
{
    private static readonly SemaphoreSlim SeedLock = new(1, 1);

    public async Task<IdentitySeedResult> SeedAsync(CancellationToken cancellationToken = default)
    {
        logger.Here().MethodEntered();
        try
        {
            await SeedLock.WaitAsync(cancellationToken);
            try
            {
                return await SeedCoreAsync(cancellationToken);
            }
            finally
            {
                SeedLock.Release();
            }
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    private async Task<IdentitySeedResult> SeedCoreAsync(CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
        using var activity = IdentityTelemetry.Source.StartActivity("identity.seed");
        logger.Here().Information("Identity seeder started");

        await configurationDb.Database.MigrateAsync(cancellationToken);
        await operationalDb.Database.MigrateAsync(cancellationToken);
        await dataProtectionDb.Database.MigrateAsync(cancellationToken);
        await adminDb.Database.MigrateAsync(cancellationToken);
        await userDb.Database.MigrateAsync(cancellationToken);
        logger.Here().Information("Identity stores migrated");

        var userRoles = await SeedUserRolesAndPermissionsAsync(cancellationToken);
        if (await IsAlreadySeededAsync(cancellationToken))
        {
            logger.Here().Information("Identity seed skipped admin baseline because stores are already seeded");
            return new IdentitySeedResult(0, userRoles, 0);
        }

        var resources = await SeedConfigurationAsync(cancellationToken);
        var roles = await SeedRolesAndPermissionsAsync(cancellationToken);
        var accounts = await SeedAccountsAsync(cancellationToken);

        var result = new IdentitySeedResult(resources, roles + userRoles, accounts);
        logger.Here().Information(
            "Identity seeder completed. Resources={ResourceCount} Roles={RoleCount} Accounts={AccountCount}",
            result.ResourceChanges,
            result.RoleChanges,
            result.AccountChanges);
        return result;
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    private async Task<int> SeedConfigurationAsync(CancellationToken cancellationToken)
    {
        var changes = 0;
        foreach (var resource in IdentityCatalog.IdentityResources)
        {
            if (!await configurationDb.IdentityResources.AnyAsync(existing => existing.Name == resource.Name, cancellationToken))
            {
                configurationDb.IdentityResources.Add(resource.ToEntity());
                changes++;
            }
        }

        foreach (var scope in IdentityCatalog.ApiScopes)
        {
            if (!await configurationDb.ApiScopes.AnyAsync(existing => existing.Name == scope.Name, cancellationToken))
            {
                configurationDb.ApiScopes.Add(scope.ToEntity());
                changes++;
            }
        }

        foreach (var resource in IdentityCatalog.ApiResources)
        {
            if (!await configurationDb.ApiResources.AnyAsync(existing => existing.Name == resource.Name, cancellationToken))
            {
                configurationDb.ApiResources.Add(resource.ToEntity());
                changes++;
            }
        }

        changes += await RemoveInvalidRoleAndPermissionApiScopesAsync(cancellationToken);

        foreach (var client in IdentityCatalog.CreateClients(clientOptions))
        {
            if (!await configurationDb.Clients.AnyAsync(existing => existing.ClientId == client.ClientId, cancellationToken))
            {
                configurationDb.Clients.Add(client.ToEntity());
                changes++;
            }
        }

        await configurationDb.SaveChangesAsync(cancellationToken);
        logger.Here().Information("Identity configuration seed applied {ChangeCount} missing catalog rows", changes);
        return changes;
    }

    private async Task<bool> IsAlreadySeededAsync(CancellationToken cancellationToken)
    {
        var hasAdminClient = await configurationDb.Clients.AnyAsync(
            client => client.ClientId == Clients.AdminSpa,
            cancellationToken);
        var hasAdminRole = await roleManager.RoleExistsAsync(Roles.Admin);
        var hasManagerRole = await roleManager.RoleExistsAsync(Roles.ContentManager);
        var hasAdminAccount = await userManager.FindByEmailAsync(seedOptions.Admin.Email) is not null;
        var hasManagerAccount = await userManager.FindByEmailAsync(seedOptions.ContentManager.Email) is not null;
        var hasIdentityAdminRole = await roleManager.RoleExistsAsync(Roles.IdentityAdmin);
        var hasIdentityAdminAccount = await userManager.FindByEmailAsync(seedOptions.IdentityAdmin.Email) is not null;
        var hasGatewayAdminRole = await roleManager.RoleExistsAsync(Roles.GatewayAdmin);
        var hasGatewayAdminAccount = await userManager.FindByEmailAsync(seedOptions.GatewayAdmin.Email) is not null;
        return hasAdminClient
            && hasAdminRole
            && hasManagerRole
            && hasIdentityAdminRole
            && hasGatewayAdminRole
            && hasAdminAccount
            && hasManagerAccount
            && hasIdentityAdminAccount
            && hasGatewayAdminAccount;
    }

    private async Task<int> RemoveInvalidRoleAndPermissionApiScopesAsync(CancellationToken cancellationToken)
    {
        var changes = 0;
        var leftoverScopes = await configurationDb.ApiScopes
            .Where(scope => scope.Name == Scopes.Roles || scope.Name == Scopes.Permissions)
            .ToListAsync(cancellationToken);
        if (leftoverScopes.Count > 0)
        {
            configurationDb.ApiScopes.RemoveRange(leftoverScopes);
            changes += leftoverScopes.Count;
        }

        var resources = await configurationDb.ApiResources
            .Include(resource => resource.Scopes)
            .ToListAsync(cancellationToken);
        foreach (var resource in resources)
        {
            var removed = resource.Scopes.RemoveAll(scope => scope.Scope == Scopes.Roles || scope.Scope == Scopes.Permissions);
            changes += removed;
        }

        if (changes > 0)
        {
            logger.Here().Information("Removed {ChangeCount} identity-scope names that were stored as API scopes", changes);
        }

        return changes;
    }

    private async Task<int> SeedRolesAndPermissionsAsync(CancellationToken cancellationToken)
    {
        var changes = 0;
        foreach (var permission in AdminPermissionCatalog.All)
        {
            if (!await adminDb.Permissions.AnyAsync(existing => existing.Name == permission.Name, cancellationToken))
            {
                adminDb.Permissions.Add(new Permission
                {
                    Name = permission.Name,
                    Category = permission.Category,
                    Description = permission.Description,
                    IsSystemPermission = true
                });
                changes++;
            }
        }

        await adminDb.SaveChangesAsync(cancellationToken);

        changes += await EnsureRoleAsync(Roles.ContentManager, "Content Manager", AdminPermissionCatalog.ContentManagerPermissions, cancellationToken);
        changes += await EnsureRoleAsync(Roles.Admin, "Administrator", AdminPermissionCatalog.AdminPermissions, cancellationToken);
        changes += await EnsureRoleAsync(Roles.IdentityAdmin, "Identity platform administrator", AdminPermissionCatalog.IdentityAdminPermissions, cancellationToken);
        changes += await EnsureRoleAsync(Roles.GatewayAdmin, "Gateway platform administrator", AdminPermissionCatalog.GatewayAdminPermissions, cancellationToken);
        logger.Here().Information("Admin role and permission seed applied {ChangeCount} changes", changes);
        return changes;
    }

    private async Task<int> SeedUserRolesAndPermissionsAsync(CancellationToken cancellationToken)
    {
        var changes = 0;
        foreach (var permission in UserPermissionCatalog.All)
        {
            if (!await userDb.Permissions.AnyAsync(existing => existing.Name == permission.Name, cancellationToken))
            {
                userDb.Permissions.Add(new Permission
                {
                    Name = permission.Name,
                    Category = permission.Category,
                    Description = permission.Description,
                    IsSystemPermission = true
                });
                changes++;
            }
        }

        await userDb.SaveChangesAsync(cancellationToken);

        changes += await EnsureUserRoleAsync(Roles.User, "Reader", UserPermissionCatalog.UserPermissions, cancellationToken);
        changes += await EnsureUserRoleAsync(Roles.ContentCreator, "Content Creator", UserPermissionCatalog.ContentCreatorPermissions, cancellationToken);
        logger.Here().Information("User role and permission seed applied {ChangeCount} changes", changes);
        return changes;
    }

    private async Task<int> EnsureUserRoleAsync(
        string roleName,
        string description,
        IReadOnlyList<string> permissionNames,
        CancellationToken cancellationToken)
    {
        var changes = 0;
        var role = await userRoleManager.FindByNameAsync(roleName);
        if (role is null)
        {
            role = new UserRole
            {
                Name = roleName,
                Description = description,
                IsSystemRole = true
            };
            var created = await userRoleManager.CreateAsync(role);
            if (!created.Succeeded)
            {
                throw new InvalidOperationException($"Failed to seed role {roleName}: {string.Join(", ", created.Errors.Select(error => error.Description))}");
            }

            changes++;
        }

        var permissions = await userDb.Permissions
            .Where(permission => permissionNames.Contains(permission.Name))
            .ToListAsync(cancellationToken);
        foreach (var permission in permissions)
        {
            if (!await userDb.RolePermissions.AnyAsync(
                    map => map.RoleId == role.Id && map.PermissionId == permission.Id,
                    cancellationToken))
            {
                userDb.RolePermissions.Add(new UserRolePermission
                {
                    RoleId = role.Id,
                    PermissionId = permission.Id
                });
                changes++;
            }
        }

        await userDb.SaveChangesAsync(cancellationToken);
        return changes;
    }

    private async Task<int> EnsureRoleAsync(
        string roleName,
        string description,
        IReadOnlyList<string> permissionNames,
        CancellationToken cancellationToken)
    {
        var changes = 0;
        var role = await roleManager.FindByNameAsync(roleName);
        if (role is null)
        {
            role = new AdminRole
            {
                Name = roleName,
                Description = description,
                IsSystemRole = true
            };
            var created = await roleManager.CreateAsync(role);
            if (!created.Succeeded)
            {
                throw new InvalidOperationException($"Failed to seed role {roleName}: {string.Join(", ", created.Errors.Select(error => error.Description))}");
            }

            changes++;
        }

        var permissions = await adminDb.Permissions
            .Where(permission => permissionNames.Contains(permission.Name))
            .ToListAsync(cancellationToken);
        foreach (var permission in permissions)
        {
            if (!await adminDb.RolePermissions.AnyAsync(
                    map => map.RoleId == role.Id && map.PermissionId == permission.Id,
                    cancellationToken))
            {
                adminDb.RolePermissions.Add(new RolePermission
                {
                    RoleId = role.Id,
                    PermissionId = permission.Id
                });
                changes++;
            }
        }

        await adminDb.SaveChangesAsync(cancellationToken);
        return changes;
    }

    private async Task<int> SeedAccountsAsync(CancellationToken cancellationToken)
    {
        var changes = 0;
        changes += await EnsureAccountAsync(seedOptions.Admin, Roles.Admin, cancellationToken);
        changes += await EnsureAccountAsync(seedOptions.ContentManager, Roles.ContentManager, cancellationToken);
        changes += await EnsureAccountAsync(seedOptions.IdentityAdmin, Roles.IdentityAdmin, cancellationToken);
        changes += await EnsureAccountAsync(seedOptions.GatewayAdmin, Roles.GatewayAdmin, cancellationToken);
        logger.Here().Information("Admin bootstrap accounts seed applied {ChangeCount} changes", changes);
        return changes;
    }

    private async Task<int> EnsureAccountAsync(SeedAccount account, string role, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(account.Email);
        if (user is not null)
        {
            if (!await userManager.IsInRoleAsync(user, role))
            {
                await userManager.AddToRoleAsync(user, role);
                return 1;
            }

            return 0;
        }

        user = new AdminUser
        {
            UserName = account.UserName,
            Email = account.Email,
            EmailConfirmed = true,
            DisplayName = account.DisplayName,
            IsActive = true,
            TwoFactorEnabled = true,
            TwoFactorChannel = AdminSecurityChannels.Email,
            PasswordChangedAt = DateTimeOffset.UtcNow,
            CreatedAt = DateTimeOffset.UtcNow
        };

        var created = await userManager.CreateAsync(user, account.Password);
        if (!created.Succeeded)
        {
            throw new InvalidOperationException($"Failed to seed account {account.Email}: {string.Join(", ", created.Errors.Select(error => error.Description))}");
        }

        await userManager.AddToRoleAsync(user, role);
        logger.Here().Information("Seeded admin-tenant account {AccountId} with role {Role}", user.Id, role);
        return 1;
    }
}

public sealed record IdentitySeedResult(int ResourceChanges, int RoleChanges, int AccountChanges);
