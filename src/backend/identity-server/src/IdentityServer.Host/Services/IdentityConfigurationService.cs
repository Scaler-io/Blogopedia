using System.Buffers.Text;
using System.Security.Cryptography;
using Blogopedia.Contracts.Constants;
using Blogopedia.Contracts.Events;
using Blogopedia.Observability;
using Duende.IdentityServer;
using Duende.IdentityServer.EntityFramework.DbContexts;
using Duende.IdentityServer.EntityFramework.Mappers;
using Duende.IdentityServer.Models;
using IdentityServer.Host.Seed;
using Microsoft.EntityFrameworkCore;
using Entities = Duende.IdentityServer.EntityFramework.Entities;

namespace IdentityServer.Host.Services;

public sealed class IdentityConfigurationService(
    ConfigurationDbContext db,
    IIdentityEmailEventPublisher events,
    Serilog.ILogger logger)
{
    public async Task<IdentityConfigOverview> GetOverviewAsync(CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var expiringBefore = DateTime.UtcNow.AddDays(30);
            return new IdentityConfigOverview(
                await db.Clients.CountAsync(cancellationToken),
                await db.ApiResources.CountAsync(cancellationToken),
                await db.ApiScopes.CountAsync(cancellationToken),
                await db.IdentityResources.CountAsync(cancellationToken),
                await db.Set<Entities.ClientSecret>().CountAsync(
                    secret => secret.Expiration != null && secret.Expiration <= expiringBefore,
                    cancellationToken));
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<ScopeChoices> GetScopeChoicesAsync(CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var identityScopes = await db.IdentityResources.AsNoTracking()
                .OrderBy(resource => resource.Name)
                .Select(resource => resource.Name)
                .ToListAsync(cancellationToken);
            var apiScopes = await db.ApiScopes.AsNoTracking()
                .OrderBy(scope => scope.Name)
                .Select(scope => scope.Name)
                .ToListAsync(cancellationToken);
            return new ScopeChoices(identityScopes, apiScopes);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<IReadOnlyList<ApiScopeSummary>> ListApiScopesAsync(CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var scopes = await db.ApiScopes.AsNoTracking()
                .Include(scope => scope.UserClaims)
                .OrderBy(scope => scope.Name)
                .ToListAsync(cancellationToken);
            var usage = await db.Set<Entities.ClientScope>().AsNoTracking()
                .GroupBy(clientScope => clientScope.Scope)
                .Select(group => new { Scope = group.Key, Count = group.Count() })
                .ToDictionaryAsync(item => item.Scope, item => item.Count, cancellationToken);
            return scopes
                .Select(scope => new ApiScopeSummary(
                    scope.Id,
                    scope.Name,
                    scope.DisplayName,
                    scope.Enabled,
                    IdentityCatalog.SystemApiScopeNames.Contains(scope.Name),
                    scope.UserClaims.Count,
                    usage.GetValueOrDefault(scope.Name)))
                .ToArray();
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<EntityDetail<ApiScopeInput>?> GetApiScopeAsync(int id, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var scope = await db.ApiScopes.AsNoTracking()
                .Include(item => item.UserClaims)
                .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
            if (scope is null)
            {
                return null;
            }

            var input = new ApiScopeInput
            {
                Name = scope.Name,
                DisplayName = scope.DisplayName,
                Description = scope.Description,
                Enabled = scope.Enabled,
                Required = scope.Required,
                Emphasize = scope.Emphasize,
                ShowInDiscoveryDocument = scope.ShowInDiscoveryDocument,
                UserClaims = IdentityConfigurationRules.JoinList(scope.UserClaims.Select(claim => claim.Type))
            };
            return new EntityDetail<ApiScopeInput>(
                scope.Id,
                IdentityCatalog.SystemApiScopeNames.Contains(scope.Name),
                input,
                await ScopeUsageAsync(scope.Name, includeApiResources: true, cancellationToken));
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<IdentityConfigResult> CreateApiScopeAsync(
        ApiScopeInput input,
        IdentityConfigActor actor,
        CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var errors = new Dictionary<string, string>(StringComparer.Ordinal);
            var name = input.Name.Trim();
            var claims = IdentityConfigurationRules.ParseList(input.UserClaims);
            IdentityConfigurationRules.ValidateName(name, nameof(ApiScopeInput.Name), errors);
            IdentityConfigurationRules.ValidateClaimTypes(claims, nameof(ApiScopeInput.UserClaims), errors);
            if (!errors.ContainsKey(nameof(ApiScopeInput.Name)) && await ScopeNameTakenAsync(name, cancellationToken))
            {
                errors[nameof(ApiScopeInput.Name)] = $"A scope or identity resource named \"{name}\" already exists.";
            }

            if (errors.Count > 0)
            {
                return IdentityConfigResult.Fail(errors);
            }

            var scope = new Entities.ApiScope
            {
                Name = name,
                DisplayName = Clean(input.DisplayName),
                Description = Clean(input.Description),
                Enabled = input.Enabled,
                Required = input.Required,
                Emphasize = input.Emphasize,
                ShowInDiscoveryDocument = input.ShowInDiscoveryDocument,
                Created = DateTime.UtcNow,
                UserClaims = claims.Select(claim => new Entities.ApiScopeClaim { Type = claim }).ToList(),
                Properties = []
            };
            db.ApiScopes.Add(scope);
            await db.SaveChangesAsync(cancellationToken);
            await AuditAsync(actor, IdentityConfigEntityTypes.ApiScope, scope.Name, IdentityConfigActions.Created, cancellationToken);
            return IdentityConfigResult.Ok(scope.Id);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<IdentityConfigResult> UpdateApiScopeAsync(
        int id,
        ApiScopeInput input,
        IdentityConfigActor actor,
        CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var scope = await db.ApiScopes
                .Include(item => item.UserClaims)
                .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
            if (scope is null)
            {
                return IdentityConfigResult.NotFound();
            }

            var errors = new Dictionary<string, string>(StringComparer.Ordinal);
            var claims = IdentityConfigurationRules.ParseList(input.UserClaims);
            IdentityConfigurationRules.ValidateClaimTypes(claims, nameof(ApiScopeInput.UserClaims), errors);
            if (!input.Enabled && IdentityCatalog.SystemApiScopeNames.Contains(scope.Name))
            {
                errors[nameof(ApiScopeInput.Enabled)] = "Seeded Blogopedia scopes cannot be disabled.";
            }

            if (errors.Count > 0)
            {
                return IdentityConfigResult.Fail(errors);
            }

            scope.DisplayName = Clean(input.DisplayName);
            scope.Description = Clean(input.Description);
            scope.Enabled = input.Enabled;
            scope.Required = input.Required;
            scope.Emphasize = input.Emphasize;
            scope.ShowInDiscoveryDocument = input.ShowInDiscoveryDocument;
            scope.Updated = DateTime.UtcNow;
            Sync(scope.UserClaims, claims, claim => claim.Type, value => new Entities.ApiScopeClaim { Type = value });
            await db.SaveChangesAsync(cancellationToken);
            await AuditAsync(actor, IdentityConfigEntityTypes.ApiScope, scope.Name, IdentityConfigActions.Updated, cancellationToken);
            return IdentityConfigResult.Ok(scope.Id);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<IdentityConfigResult> DeleteApiScopeAsync(
        int id,
        IdentityConfigActor actor,
        CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var scope = await db.ApiScopes.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
            if (scope is null)
            {
                return IdentityConfigResult.NotFound();
            }

            if (IdentityCatalog.SystemApiScopeNames.Contains(scope.Name))
            {
                return IdentityConfigResult.Fail(string.Empty, "Seeded Blogopedia scopes cannot be deleted.");
            }

            var usage = await ScopeUsageAsync(scope.Name, includeApiResources: true, cancellationToken);
            if (usage.Count > 0)
            {
                return IdentityConfigResult.Fail(
                    string.Empty,
                    $"Remove \"{scope.Name}\" from {string.Join(", ", usage)} before deleting it.");
            }

            db.ApiScopes.Remove(scope);
            await db.SaveChangesAsync(cancellationToken);
            await AuditAsync(actor, IdentityConfigEntityTypes.ApiScope, scope.Name, IdentityConfigActions.Deleted, cancellationToken);
            return IdentityConfigResult.Ok(id);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<IReadOnlyList<ApiResourceSummary>> ListApiResourcesAsync(CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var resources = await db.ApiResources.AsNoTracking()
                .Include(resource => resource.Scopes)
                .OrderBy(resource => resource.Name)
                .ToListAsync(cancellationToken);
            return resources
                .Select(resource => new ApiResourceSummary(
                    resource.Id,
                    resource.Name,
                    resource.DisplayName,
                    resource.Enabled,
                    IdentityCatalog.SystemApiResourceNames.Contains(resource.Name),
                    resource.Scopes.Select(scope => scope.Scope).OrderBy(scope => scope, StringComparer.Ordinal).ToArray()))
                .ToArray();
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<EntityDetail<ApiResourceInput>?> GetApiResourceAsync(int id, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var resource = await db.ApiResources.AsNoTracking()
                .Include(item => item.Scopes)
                .Include(item => item.UserClaims)
                .AsSplitQuery()
                .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
            if (resource is null)
            {
                return null;
            }

            var input = new ApiResourceInput
            {
                Name = resource.Name,
                DisplayName = resource.DisplayName,
                Description = resource.Description,
                Enabled = resource.Enabled,
                ShowInDiscoveryDocument = resource.ShowInDiscoveryDocument,
                RequireResourceIndicator = resource.RequireResourceIndicator,
                Scopes = resource.Scopes.Select(scope => scope.Scope).ToList(),
                UserClaims = IdentityConfigurationRules.JoinList(resource.UserClaims.Select(claim => claim.Type))
            };
            return new EntityDetail<ApiResourceInput>(
                resource.Id,
                IdentityCatalog.SystemApiResourceNames.Contains(resource.Name),
                input,
                []);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<IdentityConfigResult> CreateApiResourceAsync(
        ApiResourceInput input,
        IdentityConfigActor actor,
        CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var errors = new Dictionary<string, string>(StringComparer.Ordinal);
            var name = input.Name.Trim();
            var claims = IdentityConfigurationRules.ParseList(input.UserClaims);
            var scopes = input.Scopes.Where(scope => !string.IsNullOrWhiteSpace(scope)).Distinct(StringComparer.Ordinal).ToArray();
            IdentityConfigurationRules.ValidateName(name, nameof(ApiResourceInput.Name), errors);
            IdentityConfigurationRules.ValidateClaimTypes(claims, nameof(ApiResourceInput.UserClaims), errors);
            await ValidateApiResourceScopesAsync(scopes, errors, cancellationToken);
            if (!errors.ContainsKey(nameof(ApiResourceInput.Name))
                && await db.ApiResources.AnyAsync(resource => resource.Name == name, cancellationToken))
            {
                errors[nameof(ApiResourceInput.Name)] = $"An API resource named \"{name}\" already exists.";
            }

            if (errors.Count > 0)
            {
                return IdentityConfigResult.Fail(errors);
            }

            var resource = new Entities.ApiResource
            {
                Name = name,
                DisplayName = Clean(input.DisplayName),
                Description = Clean(input.Description),
                Enabled = input.Enabled,
                ShowInDiscoveryDocument = input.ShowInDiscoveryDocument,
                RequireResourceIndicator = input.RequireResourceIndicator,
                Created = DateTime.UtcNow,
                Scopes = scopes.Select(scope => new Entities.ApiResourceScope { Scope = scope }).ToList(),
                UserClaims = claims.Select(claim => new Entities.ApiResourceClaim { Type = claim }).ToList(),
                Secrets = [],
                Properties = []
            };
            db.ApiResources.Add(resource);
            await db.SaveChangesAsync(cancellationToken);
            await AuditAsync(actor, IdentityConfigEntityTypes.ApiResource, resource.Name, IdentityConfigActions.Created, cancellationToken);
            return IdentityConfigResult.Ok(resource.Id);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<IdentityConfigResult> UpdateApiResourceAsync(
        int id,
        ApiResourceInput input,
        IdentityConfigActor actor,
        CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var resource = await db.ApiResources
                .Include(item => item.Scopes)
                .Include(item => item.UserClaims)
                .AsSplitQuery()
                .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
            if (resource is null)
            {
                return IdentityConfigResult.NotFound();
            }

            var errors = new Dictionary<string, string>(StringComparer.Ordinal);
            var claims = IdentityConfigurationRules.ParseList(input.UserClaims);
            var scopes = input.Scopes.Where(scope => !string.IsNullOrWhiteSpace(scope)).Distinct(StringComparer.Ordinal).ToArray();
            IdentityConfigurationRules.ValidateClaimTypes(claims, nameof(ApiResourceInput.UserClaims), errors);
            await ValidateApiResourceScopesAsync(scopes, errors, cancellationToken);
            if (!input.Enabled && IdentityCatalog.SystemApiResourceNames.Contains(resource.Name))
            {
                errors[nameof(ApiResourceInput.Enabled)] = "Seeded Blogopedia API resources cannot be disabled.";
            }

            if (errors.Count > 0)
            {
                return IdentityConfigResult.Fail(errors);
            }

            resource.DisplayName = Clean(input.DisplayName);
            resource.Description = Clean(input.Description);
            resource.Enabled = input.Enabled;
            resource.ShowInDiscoveryDocument = input.ShowInDiscoveryDocument;
            resource.RequireResourceIndicator = input.RequireResourceIndicator;
            resource.Updated = DateTime.UtcNow;
            Sync(resource.Scopes, scopes, scope => scope.Scope, value => new Entities.ApiResourceScope { Scope = value });
            Sync(resource.UserClaims, claims, claim => claim.Type, value => new Entities.ApiResourceClaim { Type = value });
            await db.SaveChangesAsync(cancellationToken);
            await AuditAsync(actor, IdentityConfigEntityTypes.ApiResource, resource.Name, IdentityConfigActions.Updated, cancellationToken);
            return IdentityConfigResult.Ok(resource.Id);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<IdentityConfigResult> DeleteApiResourceAsync(
        int id,
        IdentityConfigActor actor,
        CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var resource = await db.ApiResources.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
            if (resource is null)
            {
                return IdentityConfigResult.NotFound();
            }

            if (IdentityCatalog.SystemApiResourceNames.Contains(resource.Name))
            {
                return IdentityConfigResult.Fail(string.Empty, "Seeded Blogopedia API resources cannot be deleted.");
            }

            db.ApiResources.Remove(resource);
            await db.SaveChangesAsync(cancellationToken);
            await AuditAsync(actor, IdentityConfigEntityTypes.ApiResource, resource.Name, IdentityConfigActions.Deleted, cancellationToken);
            return IdentityConfigResult.Ok(id);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<IReadOnlyList<IdentityResourceSummary>> ListIdentityResourcesAsync(CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var resources = await db.IdentityResources.AsNoTracking()
                .Include(resource => resource.UserClaims)
                .OrderBy(resource => resource.Name)
                .ToListAsync(cancellationToken);
            return resources
                .Select(resource => new IdentityResourceSummary(
                    resource.Id,
                    resource.Name,
                    resource.DisplayName,
                    resource.Enabled,
                    IdentityCatalog.SystemIdentityResourceNames.Contains(resource.Name),
                    resource.UserClaims.Select(claim => claim.Type).OrderBy(claim => claim, StringComparer.Ordinal).ToArray()))
                .ToArray();
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<EntityDetail<IdentityResourceInput>?> GetIdentityResourceAsync(int id, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var resource = await db.IdentityResources.AsNoTracking()
                .Include(item => item.UserClaims)
                .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
            if (resource is null)
            {
                return null;
            }

            var input = new IdentityResourceInput
            {
                Name = resource.Name,
                DisplayName = resource.DisplayName,
                Description = resource.Description,
                Enabled = resource.Enabled,
                Required = resource.Required,
                Emphasize = resource.Emphasize,
                ShowInDiscoveryDocument = resource.ShowInDiscoveryDocument,
                UserClaims = IdentityConfigurationRules.JoinList(resource.UserClaims.Select(claim => claim.Type))
            };
            return new EntityDetail<IdentityResourceInput>(
                resource.Id,
                IdentityCatalog.SystemIdentityResourceNames.Contains(resource.Name),
                input,
                await ScopeUsageAsync(resource.Name, includeApiResources: false, cancellationToken));
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<IdentityConfigResult> CreateIdentityResourceAsync(
        IdentityResourceInput input,
        IdentityConfigActor actor,
        CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var errors = new Dictionary<string, string>(StringComparer.Ordinal);
            var name = input.Name.Trim();
            var claims = IdentityConfigurationRules.ParseList(input.UserClaims);
            IdentityConfigurationRules.ValidateName(name, nameof(IdentityResourceInput.Name), errors);
            IdentityConfigurationRules.ValidateClaimTypes(claims, nameof(IdentityResourceInput.UserClaims), errors, required: true);
            if (!errors.ContainsKey(nameof(IdentityResourceInput.Name)) && await ScopeNameTakenAsync(name, cancellationToken))
            {
                errors[nameof(IdentityResourceInput.Name)] = $"A scope or identity resource named \"{name}\" already exists.";
            }

            if (errors.Count > 0)
            {
                return IdentityConfigResult.Fail(errors);
            }

            var resource = new Entities.IdentityResource
            {
                Name = name,
                DisplayName = Clean(input.DisplayName),
                Description = Clean(input.Description),
                Enabled = input.Enabled,
                Required = input.Required,
                Emphasize = input.Emphasize,
                ShowInDiscoveryDocument = input.ShowInDiscoveryDocument,
                Created = DateTime.UtcNow,
                UserClaims = claims.Select(claim => new Entities.IdentityResourceClaim { Type = claim }).ToList(),
                Properties = []
            };
            db.IdentityResources.Add(resource);
            await db.SaveChangesAsync(cancellationToken);
            await AuditAsync(actor, IdentityConfigEntityTypes.IdentityResource, resource.Name, IdentityConfigActions.Created, cancellationToken);
            return IdentityConfigResult.Ok(resource.Id);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<IdentityConfigResult> UpdateIdentityResourceAsync(
        int id,
        IdentityResourceInput input,
        IdentityConfigActor actor,
        CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var resource = await db.IdentityResources
                .Include(item => item.UserClaims)
                .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
            if (resource is null)
            {
                return IdentityConfigResult.NotFound();
            }

            var errors = new Dictionary<string, string>(StringComparer.Ordinal);
            var claims = IdentityConfigurationRules.ParseList(input.UserClaims);
            IdentityConfigurationRules.ValidateClaimTypes(claims, nameof(IdentityResourceInput.UserClaims), errors, required: true);
            if (!input.Enabled && IdentityCatalog.SystemIdentityResourceNames.Contains(resource.Name))
            {
                errors[nameof(IdentityResourceInput.Enabled)] = "Seeded identity resources cannot be disabled.";
            }

            if (errors.Count > 0)
            {
                return IdentityConfigResult.Fail(errors);
            }

            resource.DisplayName = Clean(input.DisplayName);
            resource.Description = Clean(input.Description);
            resource.Enabled = input.Enabled;
            resource.Required = input.Required;
            resource.Emphasize = input.Emphasize;
            resource.ShowInDiscoveryDocument = input.ShowInDiscoveryDocument;
            resource.Updated = DateTime.UtcNow;
            Sync(resource.UserClaims, claims, claim => claim.Type, value => new Entities.IdentityResourceClaim { Type = value });
            await db.SaveChangesAsync(cancellationToken);
            await AuditAsync(actor, IdentityConfigEntityTypes.IdentityResource, resource.Name, IdentityConfigActions.Updated, cancellationToken);
            return IdentityConfigResult.Ok(resource.Id);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<IdentityConfigResult> DeleteIdentityResourceAsync(
        int id,
        IdentityConfigActor actor,
        CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var resource = await db.IdentityResources.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
            if (resource is null)
            {
                return IdentityConfigResult.NotFound();
            }

            if (IdentityCatalog.SystemIdentityResourceNames.Contains(resource.Name))
            {
                return IdentityConfigResult.Fail(string.Empty, "Seeded identity resources cannot be deleted.");
            }

            var usage = await ScopeUsageAsync(resource.Name, includeApiResources: false, cancellationToken);
            if (usage.Count > 0)
            {
                return IdentityConfigResult.Fail(
                    string.Empty,
                    $"Remove \"{resource.Name}\" from {string.Join(", ", usage)} before deleting it.");
            }

            db.IdentityResources.Remove(resource);
            await db.SaveChangesAsync(cancellationToken);
            await AuditAsync(actor, IdentityConfigEntityTypes.IdentityResource, resource.Name, IdentityConfigActions.Deleted, cancellationToken);
            return IdentityConfigResult.Ok(id);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<IReadOnlyList<ClientSummary>> ListClientsAsync(CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var clients = await db.Clients.AsNoTracking()
                .Include(client => client.AllowedGrantTypes)
                .Include(client => client.AllowedScopes)
                .Include(client => client.ClientSecrets)
                .Include(client => client.Properties)
                .AsSplitQuery()
                .OrderBy(client => client.ClientId)
                .ToListAsync(cancellationToken);
            return clients
                .Select(client => new ClientSummary(
                    client.Id,
                    client.ClientId,
                    client.ClientName,
                    client.Enabled,
                    IdentityCatalog.SystemClientIds.Contains(client.ClientId),
                    client.RequireClientSecret,
                    ResolveTenant(client),
                    client.AllowedGrantTypes.Select(grant => grant.GrantType).ToArray(),
                    client.AllowedScopes.Count,
                    client.ClientSecrets.Count))
                .ToArray();
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<ClientDetail?> GetClientAsync(int id, CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var client = await LoadClientAsync(id, tracking: false, cancellationToken);
            if (client is null)
            {
                return null;
            }

            var settings = new ClientSettingsInput
            {
                ClientName = client.ClientName ?? client.ClientId,
                Description = client.Description,
                Enabled = client.Enabled,
                Tenant = ResolveTenant(client),
                RequireClientSecret = client.RequireClientSecret,
                GrantTypes = client.AllowedGrantTypes.Select(grant => grant.GrantType).ToList(),
                AllowedScopes = client.AllowedScopes
                    .Select(scope => scope.Scope)
                    .Where(scope => scope != Scopes.OfflineAccess)
                    .ToList(),
                RedirectUris = IdentityConfigurationRules.JoinList(client.RedirectUris.Select(uri => uri.RedirectUri)),
                PostLogoutRedirectUris = IdentityConfigurationRules.JoinList(client.PostLogoutRedirectUris.Select(uri => uri.PostLogoutRedirectUri)),
                AllowedCorsOrigins = IdentityConfigurationRules.JoinList(client.AllowedCorsOrigins.Select(origin => origin.Origin)),
                AllowOfflineAccess = client.AllowOfflineAccess,
                RequireConsent = client.RequireConsent,
                AccessTokenLifetime = client.AccessTokenLifetime,
                IdentityTokenLifetime = client.IdentityTokenLifetime,
                AuthorizationCodeLifetime = client.AuthorizationCodeLifetime,
                AbsoluteRefreshTokenLifetime = client.AbsoluteRefreshTokenLifetime,
                SlidingRefreshTokenLifetime = client.SlidingRefreshTokenLifetime,
                RefreshTokenUsage = ((TokenUsage)client.RefreshTokenUsage).ToString(),
                RefreshTokenExpiration = ((TokenExpiration)client.RefreshTokenExpiration).ToString(),
                AccessTokenType = ((AccessTokenType)client.AccessTokenType).ToString()
            };
            var secrets = client.ClientSecrets
                .OrderByDescending(secret => secret.Created)
                .Select(secret => new ClientSecretSummary(secret.Id, secret.Description, secret.Created, secret.Expiration))
                .ToArray();
            return new ClientDetail(
                client.Id,
                client.ClientId,
                IdentityCatalog.SystemClientIds.Contains(client.ClientId),
                settings,
                secrets,
                client.Created,
                client.Updated);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<IdentityConfigResult> CreateClientAsync(
        ClientCreateInput input,
        bool canCreateSecret,
        IdentityConfigActor actor,
        CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var errors = new Dictionary<string, string>(StringComparer.Ordinal);
            var template = (input.Template ?? string.Empty).Trim().ToLowerInvariant();
            if (!IdentityClientTemplates.All.Contains(template))
            {
                errors[nameof(ClientCreateInput.Template)] = "Choose a client type.";
                return IdentityConfigResult.Fail(errors);
            }

            var clientId = input.ClientId.Trim();
            IdentityConfigurationRules.ValidateClientId(clientId, errors);
            if (!errors.ContainsKey(nameof(ClientCreateInput.ClientId))
                && await db.Clients.AnyAsync(client => client.ClientId == clientId, cancellationToken))
            {
                errors[nameof(ClientCreateInput.ClientId)] = $"Client \"{clientId}\" is already registered.";
            }

            var needsSecret = IdentityClientTemplates.NeedsSecret(template);
            if (needsSecret && !canCreateSecret)
            {
                errors[string.Empty] = "This client type needs a secret. Generating secrets requires identity-secret:manage.";
            }

            var isMachine = template == IdentityClientTemplates.Machine;
            IReadOnlyList<string> redirects = isMachine ? [] : IdentityConfigurationRules.ParseList(input.RedirectUris);
            IReadOnlyList<string> postLogout = isMachine ? [] : IdentityConfigurationRules.ParseList(input.PostLogoutRedirectUris);
            IReadOnlyList<string> cors = template == IdentityClientTemplates.Spa
                ? IdentityConfigurationRules.DeriveOrigins(redirects.Concat(postLogout))
                : [];
            var tenant = isMachine ? null : Clean(input.Tenant);
            var offline = !isMachine && input.AllowOfflineAccess;
            var scopes = NormalizeScopes(input.AllowedScopes);
            IReadOnlyList<string> grants = isMachine
                ? [IdentityGrantTypes.ClientCredentials]
                : [IdentityGrantTypes.AuthorizationCode];
            var defaults = new Client();
            var refreshTokenUsage = needsSecret ? defaults.RefreshTokenUsage : TokenUsage.OneTimeOnly;
            var shape = await BuildShapeAsync(
                grants,
                needsSecret,
                hasSecrets: false,
                tenant,
                scopes,
                redirects,
                postLogout,
                cors,
                offline,
                allowPrivateUseScheme: template == IdentityClientTemplates.Native,
                refreshTokenUsage,
                defaults.AccessTokenLifetime,
                defaults.IdentityTokenLifetime,
                defaults.AuthorizationCodeLifetime,
                defaults.AbsoluteRefreshTokenLifetime,
                defaults.SlidingRefreshTokenLifetime,
                cancellationToken);
            IdentityConfigurationRules.ValidateClient(shape, errors);
            if (errors.ContainsKey(nameof(ClientCreateInput.RedirectUris))
                || errors.ContainsKey(nameof(ClientCreateInput.PostLogoutRedirectUris)))
            {
                errors.Remove(nameof(ClientSettingsInput.AllowedCorsOrigins));
            }

            if (errors.Count > 0)
            {
                return IdentityConfigResult.Fail(errors);
            }

            var model = new Client
            {
                ClientId = clientId,
                ClientName = input.ClientName.Trim(),
                Description = Clean(input.Description),
                AllowedGrantTypes = grants.ToList(),
                RequireClientSecret = needsSecret,
                RequirePkce = true,
                AllowPlainTextPkce = false,
                AllowOfflineAccess = offline,
                RefreshTokenUsage = refreshTokenUsage,
                RequireConsent = false,
                RedirectUris = redirects.ToList(),
                PostLogoutRedirectUris = postLogout.ToList(),
                AllowedCorsOrigins = cors.ToList(),
                AllowedScopes = WithOfflineAccess(scopes, offline).ToList()
            };
            if (tenant is not null)
            {
                model.Properties[IdentityClientProperties.Tenant] = tenant;
            }

            string? rawSecret = null;
            if (needsSecret)
            {
                (rawSecret, var hashedSecret) = GenerateSecret();
                model.ClientSecrets.Add(new Secret(hashedSecret, Clean(input.SecretDescription) ?? "Initial secret"));
            }

            var entity = model.ToEntity();
            entity.Created = DateTime.UtcNow;
            db.Clients.Add(entity);
            await db.SaveChangesAsync(cancellationToken);
            await AuditAsync(actor, IdentityConfigEntityTypes.Client, entity.ClientId, IdentityConfigActions.Created, cancellationToken);
            if (rawSecret is not null)
            {
                await AuditAsync(actor, IdentityConfigEntityTypes.ClientSecret, entity.ClientId, IdentityConfigActions.SecretCreated, cancellationToken);
            }

            return IdentityConfigResult.Ok(entity.Id, rawSecret);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<IdentityConfigResult> UpdateClientAsync(
        int id,
        ClientSettingsInput input,
        IdentityConfigActor actor,
        CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var client = await LoadClientAsync(id, tracking: true, cancellationToken);
            if (client is null)
            {
                return IdentityConfigResult.NotFound();
            }

            var errors = new Dictionary<string, string>(StringComparer.Ordinal);
            if (!input.Enabled && IdentityCatalog.SystemClientIds.Contains(client.ClientId))
            {
                errors[nameof(ClientSettingsInput.Enabled)] = "Seeded Blogopedia clients cannot be disabled.";
            }

            if (!Enum.TryParse<TokenUsage>(input.RefreshTokenUsage, ignoreCase: true, out var refreshUsage))
            {
                errors[nameof(ClientSettingsInput.RefreshTokenUsage)] = "Choose a refresh token usage.";
            }

            if (!Enum.TryParse<TokenExpiration>(input.RefreshTokenExpiration, ignoreCase: true, out var refreshExpiration))
            {
                errors[nameof(ClientSettingsInput.RefreshTokenExpiration)] = "Choose a refresh token expiration.";
            }

            if (!Enum.TryParse<AccessTokenType>(input.AccessTokenType, ignoreCase: true, out var accessTokenType))
            {
                errors[nameof(ClientSettingsInput.AccessTokenType)] = "Choose an access token type.";
            }

            var grants = input.GrantTypes
                .Where(grant => !string.IsNullOrWhiteSpace(grant))
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            var scopes = NormalizeScopes(input.AllowedScopes);
            var redirects = IdentityConfigurationRules.ParseList(input.RedirectUris);
            var postLogout = IdentityConfigurationRules.ParseList(input.PostLogoutRedirectUris);
            var cors = IdentityConfigurationRules.ParseList(input.AllowedCorsOrigins)
                .Select(origin => origin.TrimEnd('/'))
                .ToArray();
            var tenant = Clean(input.Tenant);
            var shape = await BuildShapeAsync(
                grants,
                input.RequireClientSecret,
                hasSecrets: client.ClientSecrets.Count > 0,
                tenant,
                scopes,
                redirects,
                postLogout,
                cors,
                input.AllowOfflineAccess,
                allowPrivateUseScheme: !input.RequireClientSecret,
                refreshUsage,
                input.AccessTokenLifetime,
                input.IdentityTokenLifetime,
                input.AuthorizationCodeLifetime,
                input.AbsoluteRefreshTokenLifetime,
                input.SlidingRefreshTokenLifetime,
                cancellationToken);
            IdentityConfigurationRules.ValidateClient(shape, errors);
            if (errors.Count > 0)
            {
                return IdentityConfigResult.Fail(errors);
            }

            client.ClientName = input.ClientName.Trim();
            client.Description = Clean(input.Description);
            client.Enabled = input.Enabled;
            client.RequireClientSecret = input.RequireClientSecret;
            client.RequirePkce = true;
            client.AllowPlainTextPkce = false;
            client.AllowOfflineAccess = input.AllowOfflineAccess;
            client.RequireConsent = input.RequireConsent;
            client.AccessTokenLifetime = input.AccessTokenLifetime;
            client.IdentityTokenLifetime = input.IdentityTokenLifetime;
            client.AuthorizationCodeLifetime = input.AuthorizationCodeLifetime;
            client.AbsoluteRefreshTokenLifetime = input.AbsoluteRefreshTokenLifetime;
            client.SlidingRefreshTokenLifetime = input.SlidingRefreshTokenLifetime;
            client.RefreshTokenUsage = (int)refreshUsage;
            client.RefreshTokenExpiration = (int)refreshExpiration;
            client.AccessTokenType = (int)accessTokenType;
            client.Updated = DateTime.UtcNow;
            Sync(client.AllowedGrantTypes, grants, grant => grant.GrantType, value => new Entities.ClientGrantType { GrantType = value });
            Sync(client.AllowedScopes, WithOfflineAccess(scopes, input.AllowOfflineAccess).ToArray(), scope => scope.Scope, value => new Entities.ClientScope { Scope = value });
            Sync(client.RedirectUris, redirects, uri => uri.RedirectUri, value => new Entities.ClientRedirectUri { RedirectUri = value });
            Sync(client.PostLogoutRedirectUris, postLogout, uri => uri.PostLogoutRedirectUri, value => new Entities.ClientPostLogoutRedirectUri { PostLogoutRedirectUri = value });
            Sync(client.AllowedCorsOrigins, cors, origin => origin.Origin, value => new Entities.ClientCorsOrigin { Origin = value });
            client.Properties.RemoveAll(property => property.Key == IdentityClientProperties.Tenant && property.Value != tenant);
            if (tenant is not null && !client.Properties.Any(property => property.Key == IdentityClientProperties.Tenant))
            {
                client.Properties.Add(new Entities.ClientProperty { Key = IdentityClientProperties.Tenant, Value = tenant });
            }

            await db.SaveChangesAsync(cancellationToken);
            await AuditAsync(actor, IdentityConfigEntityTypes.Client, client.ClientId, IdentityConfigActions.Updated, cancellationToken);
            return IdentityConfigResult.Ok(client.Id);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<IdentityConfigResult> DeleteClientAsync(
        int id,
        IdentityConfigActor actor,
        CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var client = await db.Clients.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
            if (client is null)
            {
                return IdentityConfigResult.NotFound();
            }

            if (IdentityCatalog.SystemClientIds.Contains(client.ClientId))
            {
                return IdentityConfigResult.Fail(string.Empty, "Seeded Blogopedia clients cannot be deleted.");
            }

            db.Clients.Remove(client);
            await db.SaveChangesAsync(cancellationToken);
            await AuditAsync(actor, IdentityConfigEntityTypes.Client, client.ClientId, IdentityConfigActions.Deleted, cancellationToken);
            return IdentityConfigResult.Ok(id);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<IdentityConfigResult> CreateClientSecretAsync(
        int id,
        ClientSecretInput input,
        IdentityConfigActor actor,
        CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var client = await db.Clients
                .Include(item => item.ClientSecrets)
                .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
            if (client is null)
            {
                return IdentityConfigResult.NotFound();
            }

            if (!client.RequireClientSecret)
            {
                return IdentityConfigResult.Fail(string.Empty, "Public clients do not use secrets. Make the client confidential first.");
            }

            if (input.ExpiresInDays is { } days && (days < 1 || days > IdentityConfigurationRules.MaxSecretLifetimeDays))
            {
                return IdentityConfigResult.Fail(
                    nameof(ClientSecretInput.ExpiresInDays),
                    $"Choose an expiry between 1 and {IdentityConfigurationRules.MaxSecretLifetimeDays} days, or no expiry.");
            }

            var (rawSecret, hashedSecret) = GenerateSecret();
            var now = DateTime.UtcNow;
            client.ClientSecrets.Add(new Entities.ClientSecret
            {
                Value = hashedSecret,
                Type = IdentityServerConstants.SecretTypes.SharedSecret,
                Description = input.Description.Trim(),
                Created = now,
                Expiration = input.ExpiresInDays is { } expiresInDays ? now.AddDays(expiresInDays) : null
            });
            client.Updated = now;
            await db.SaveChangesAsync(cancellationToken);
            await AuditAsync(actor, IdentityConfigEntityTypes.ClientSecret, client.ClientId, IdentityConfigActions.SecretCreated, cancellationToken);
            return IdentityConfigResult.Ok(client.Id, rawSecret);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public async Task<IdentityConfigResult> RevokeClientSecretAsync(
        int id,
        int secretId,
        IdentityConfigActor actor,
        CancellationToken cancellationToken)
    {
        logger.Here().MethodEntered();
        try
        {
            var client = await db.Clients
                .Include(item => item.ClientSecrets)
                .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
            var secret = client?.ClientSecrets.SingleOrDefault(item => item.Id == secretId);
            if (client is null || secret is null)
            {
                return IdentityConfigResult.NotFound();
            }

            var now = DateTime.UtcNow;
            var isActive = secret.Expiration is null || secret.Expiration > now;
            var activeCount = client.ClientSecrets.Count(item => item.Expiration is null || item.Expiration > now);
            if (client.RequireClientSecret && isActive && activeCount <= 1)
            {
                return IdentityConfigResult.Fail(string.Empty, "Generate a replacement secret before revoking the last active one.");
            }

            client.ClientSecrets.Remove(secret);
            client.Updated = now;
            await db.SaveChangesAsync(cancellationToken);
            await AuditAsync(actor, IdentityConfigEntityTypes.ClientSecret, client.ClientId, IdentityConfigActions.SecretRevoked, cancellationToken);
            return IdentityConfigResult.Ok(client.Id);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    public static (string Raw, string Hashed) GenerateSecret()
    {
        var raw = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        return (raw, raw.Sha256());
    }

    private async Task<Entities.Client?> LoadClientAsync(int id, bool tracking, CancellationToken cancellationToken)
    {
        var query = db.Clients
            .Include(client => client.AllowedGrantTypes)
            .Include(client => client.AllowedScopes)
            .Include(client => client.RedirectUris)
            .Include(client => client.PostLogoutRedirectUris)
            .Include(client => client.AllowedCorsOrigins)
            .Include(client => client.ClientSecrets)
            .Include(client => client.Properties)
            .AsSplitQuery();
        return await (tracking ? query : query.AsNoTracking())
            .SingleOrDefaultAsync(client => client.Id == id, cancellationToken);
    }

    private async Task<ClientShape> BuildShapeAsync(
        IReadOnlyList<string> grants,
        bool requireClientSecret,
        bool hasSecrets,
        string? tenant,
        IReadOnlyList<string> scopes,
        IReadOnlyList<string> redirects,
        IReadOnlyList<string> postLogout,
        IReadOnlyList<string> cors,
        bool allowOfflineAccess,
        bool allowPrivateUseScheme,
        TokenUsage refreshUsage,
        int accessTokenLifetime,
        int identityTokenLifetime,
        int authorizationCodeLifetime,
        int absoluteRefreshTokenLifetime,
        int slidingRefreshTokenLifetime,
        CancellationToken cancellationToken)
    {
        var choices = await GetScopeChoicesAsync(cancellationToken);
        return new ClientShape(
            grants,
            requireClientSecret,
            hasSecrets,
            tenant,
            scopes,
            redirects,
            postLogout,
            cors,
            allowOfflineAccess,
            allowPrivateUseScheme,
            refreshUsage,
            accessTokenLifetime,
            identityTokenLifetime,
            authorizationCodeLifetime,
            absoluteRefreshTokenLifetime,
            slidingRefreshTokenLifetime,
            choices.IdentityScopes.ToHashSet(StringComparer.Ordinal),
            choices.ApiScopes.ToHashSet(StringComparer.Ordinal));
    }

    private async Task ValidateApiResourceScopesAsync(
        IReadOnlyList<string> scopes,
        IDictionary<string, string> errors,
        CancellationToken cancellationToken)
    {
        if (scopes.Count == 0)
        {
            errors[nameof(ApiResourceInput.Scopes)] = "Choose at least one API scope for this resource.";
            return;
        }

        var known = await db.ApiScopes.AsNoTracking()
            .Where(scope => scopes.Contains(scope.Name))
            .Select(scope => scope.Name)
            .ToListAsync(cancellationToken);
        var missing = scopes.FirstOrDefault(scope => !known.Contains(scope));
        if (missing is not null)
        {
            errors[nameof(ApiResourceInput.Scopes)] = $"API scope \"{missing}\" does not exist.";
        }
    }

    private async Task<bool> ScopeNameTakenAsync(string name, CancellationToken cancellationToken) =>
        await db.ApiScopes.AnyAsync(scope => scope.Name == name, cancellationToken)
        || await db.IdentityResources.AnyAsync(resource => resource.Name == name, cancellationToken);

    private async Task<IReadOnlyList<string>> ScopeUsageAsync(
        string scopeName,
        bool includeApiResources,
        CancellationToken cancellationToken)
    {
        var usage = await db.Clients.AsNoTracking()
            .Where(client => client.AllowedScopes.Any(scope => scope.Scope == scopeName))
            .OrderBy(client => client.ClientId)
            .Select(client => "client " + client.ClientId)
            .ToListAsync(cancellationToken);
        if (includeApiResources)
        {
            usage.AddRange(await db.ApiResources.AsNoTracking()
                .Where(resource => resource.Scopes.Any(scope => scope.Scope == scopeName))
                .OrderBy(resource => resource.Name)
                .Select(resource => "API resource " + resource.Name)
                .ToListAsync(cancellationToken));
        }

        return usage;
    }

    private async Task AuditAsync(
        IdentityConfigActor actor,
        string entityType,
        string entityKey,
        string action,
        CancellationToken cancellationToken)
    {
        logger.Here().Information(
            "Identity configuration {Action} on {EntityType} {EntityKey} by {AccountId}",
            action,
            entityType,
            entityKey,
            actor.AccountId);
        await events.PublishAsync(
            new IdentityConfigurationChanged
            {
                EventId = Guid.NewGuid(),
                OccurredAt = DateTimeOffset.UtcNow,
                CorrelationId = actor.CorrelationId,
                AccountId = actor.AccountId,
                Tenant = Tenants.Admin,
                EntityType = entityType,
                EntityKey = entityKey,
                Action = action
            },
            cancellationToken);
    }

    private static string? ResolveTenant(Entities.Client client)
    {
        var stored = client.Properties.FirstOrDefault(property => property.Key == IdentityClientProperties.Tenant)?.Value;
        if (!string.IsNullOrWhiteSpace(stored))
        {
            return stored;
        }

        return client.ClientId switch
        {
            Clients.AdminSpa => Tenants.Admin,
            Clients.UserSpa or Clients.UserWeb or Clients.Mobile => Tenants.User,
            _ => null
        };
    }

    private static IReadOnlyList<string> NormalizeScopes(IEnumerable<string> scopes) =>
        scopes
            .Where(scope => !string.IsNullOrWhiteSpace(scope) && scope != Scopes.OfflineAccess)
            .Select(scope => scope.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToArray();

    private static IEnumerable<string> WithOfflineAccess(IReadOnlyList<string> scopes, bool allowOfflineAccess) =>
        allowOfflineAccess ? scopes.Append(Scopes.OfflineAccess) : scopes;

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static void Sync<T>(
        List<T> items,
        IReadOnlyCollection<string> values,
        Func<T, string> key,
        Func<string, T> create)
    {
        items.RemoveAll(item => !values.Contains(key(item)));
        foreach (var value in values.Where(value => !items.Any(item => key(item) == value)))
        {
            items.Add(create(value));
        }
    }
}
