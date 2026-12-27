using Duende.IdentityServer.EntityFramework.DbContexts;
using Duende.IdentityServer.EntityFramework.Options;
using IdentityServer.Host.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;

namespace IdentityServer.Host.Data;

public sealed class UserIdentityDesignTimeFactory : IDesignTimeDbContextFactory<UserIdentityDbContext>
{
    public UserIdentityDbContext CreateDbContext(string[] args)
    {
        var stores = ConnectionStringResolver.Resolve(DesignTimeConfiguration.Build());
        var options = new DbContextOptionsBuilder<UserIdentityDbContext>()
            .UseNpgsql(stores.UserUsers, sql => sql.MigrationsAssembly(typeof(UserIdentityDbContext).Assembly.FullName))
            .Options;
        return new UserIdentityDbContext(options);
    }
}

public sealed class AdminIdentityDesignTimeFactory : IDesignTimeDbContextFactory<AdminIdentityDbContext>
{
    public AdminIdentityDbContext CreateDbContext(string[] args)
    {
        var stores = ConnectionStringResolver.Resolve(DesignTimeConfiguration.Build());
        var options = new DbContextOptionsBuilder<AdminIdentityDbContext>()
            .UseNpgsql(stores.AdminUsers, sql => sql.MigrationsAssembly(typeof(AdminIdentityDbContext).Assembly.FullName))
            .Options;
        return new AdminIdentityDbContext(options);
    }
}

public sealed class IdentityDataProtectionDesignTimeFactory : IDesignTimeDbContextFactory<IdentityDataProtectionDbContext>
{
    public IdentityDataProtectionDbContext CreateDbContext(string[] args)
    {
        var stores = ConnectionStringResolver.Resolve(DesignTimeConfiguration.Build());
        var options = new DbContextOptionsBuilder<IdentityDataProtectionDbContext>()
            .UseNpgsql(stores.IdsOperational, sql => sql.MigrationsAssembly(typeof(IdentityDataProtectionDbContext).Assembly.FullName))
            .Options;
        return new IdentityDataProtectionDbContext(options);
    }
}

public sealed class ConfigurationDesignTimeFactory : IDesignTimeDbContextFactory<ConfigurationDbContext>
{
    public ConfigurationDbContext CreateDbContext(string[] args)
    {
        var stores = ConnectionStringResolver.Resolve(DesignTimeConfiguration.Build());
        var services = new ServiceCollection();
        services.AddSingleton(new ConfigurationStoreOptions());
        var options = new DbContextOptionsBuilder<ConfigurationDbContext>()
            .UseNpgsql(stores.IdsConfig, sql => sql.MigrationsAssembly(typeof(AdminIdentityDbContext).Assembly.GetName().Name))
            .UseApplicationServiceProvider(services.BuildServiceProvider())
            .Options;
        return new ConfigurationDbContext(options);
    }
}

public sealed class PersistedGrantDesignTimeFactory : IDesignTimeDbContextFactory<PersistedGrantDbContext>
{
    public PersistedGrantDbContext CreateDbContext(string[] args)
    {
        var stores = ConnectionStringResolver.Resolve(DesignTimeConfiguration.Build());
        var services = new ServiceCollection();
        services.AddSingleton(new OperationalStoreOptions());
        var options = new DbContextOptionsBuilder<PersistedGrantDbContext>()
            .UseNpgsql(stores.IdsOperational, sql => sql.MigrationsAssembly(typeof(AdminIdentityDbContext).Assembly.GetName().Name))
            .UseApplicationServiceProvider(services.BuildServiceProvider())
            .Options;
        return new PersistedGrantDbContext(options);
    }
}

internal static class DesignTimeConfiguration
{
    public static IConfiguration Build()
    {
        return new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();
    }
}
