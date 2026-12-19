using System.Text;
using Blogopedia.Contracts.Constants;
using Gateway.Api.Services.Apis;
using Gateway.Api.Services.Authorization;
using Gateway.Api.Services.Clusters;
using Gateway.Api.Services.Routes;
using Microsoft.OpenApi;
using Yarp.ReverseProxy.Configuration;
using Yarp.ReverseProxy.LoadBalancing;

namespace Gateway.Api.Services.Import;

public static class OpenApiRouteGenerator
{
    public const string CatchAllSegment = "{**catch-all}";
    public const string OperationIdMetadata = "openapi.operationId";
    public const string PathPatternTransform = "PathPattern";
    public const string DestinationName = "primary";
    public const string DefaultHealthPath = "/health";

    private static readonly string[] ExcludedPrefixes = ["/internal", "/health", "/swagger", "/openapi"];

    public static ImportDraftModel Generate(OpenApiDocument document, Uri sourceUrl, ImportPreviewInput input)
    {
        var slug = string.IsNullOrWhiteSpace(input.Slug) ? Slugify(input.Name) : input.Slug.Trim();
        var clusterId = $"{slug}-cluster";
        var (destination, serverBasePath) = ResolveServer(document, sourceUrl);
        var warnings = new List<string>();
        var operations = CollectOperations(document, serverBasePath, warnings);

        var upstreamPrefix = CommonPrefix(operations.Select(operation => operation.UpstreamPath));
        var publicPrefix = string.IsNullOrWhiteSpace(input.PathPrefix) ? upstreamPrefix : TrimTrailingSlash(input.PathPrefix.Trim());
        var defaultPolicy = string.IsNullOrWhiteSpace(input.DefaultAuthPolicy) ? GatewayPolicyName.Default : input.DefaultAuthPolicy.Trim();

        var routes = input.RouteMode == RouteMode.Prefix
            ? BuildPrefixRoute(slug, clusterId, operations, upstreamPrefix, publicPrefix, defaultPolicy, warnings)
            : BuildOperationRoutes(slug, clusterId, operations, upstreamPrefix, publicPrefix, defaultPolicy);

        return new ImportDraftModel
        {
            Api = new ApiInput
            {
                Name = input.Name.Trim(),
                Slug = slug,
                Description = Truncate(document.Info?.Description, 2000),
                OpenApiUrl = sourceUrl.ToString(),
                BasePath = string.IsNullOrEmpty(publicPrefix) ? null : publicPrefix,
                SubscriptionRequired = true
            },
            Cluster = new ClusterInput
            {
                ClusterId = clusterId,
                LoadBalancingPolicy = LoadBalancingPolicies.PowerOfTwoChoices,
                HealthCheck = new HealthCheckConfig
                {
                    Passive = new PassiveHealthCheckConfig { Enabled = true },
                    Active = new ActiveHealthCheckConfig { Enabled = false, Path = DefaultHealthPath }
                },
                Destinations = [new DestinationInput { Name = DestinationName, Address = destination }]
            },
            Routes = routes,
            Warnings = warnings
        };
    }

    public static string Slugify(string value)
    {
        var builder = new StringBuilder(value.Length);
        foreach (var character in value.Trim().ToLowerInvariant())
        {
            if (char.IsAsciiLetterOrDigit(character))
            {
                builder.Append(character);
            }
            else if (builder.Length > 0 && builder[^1] != '-')
            {
                builder.Append('-');
            }
        }

        var slug = builder.ToString().Trim('-');
        return slug.Length > 80 ? slug[..80].TrimEnd('-') : slug;
    }

    public static string RouteKey(string? path, IEnumerable<string>? methods) =>
        $"{path?.ToLowerInvariant()}|{string.Join(',', (methods ?? []).Select(method => method.ToUpperInvariant()).Order(StringComparer.Ordinal))}";

    private static List<RouteInput> BuildOperationRoutes(
        string slug,
        string clusterId,
        IReadOnlyList<ImportedOperation> operations,
        string upstreamPrefix,
        string publicPrefix,
        string defaultPolicy)
    {
        var routeIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var routes = new List<RouteInput>();
        foreach (var operation in operations)
        {
            var publicPath = publicPrefix + operation.UpstreamPath[upstreamPrefix.Length..];
            if (string.IsNullOrEmpty(publicPath))
            {
                publicPath = "/";
            }

            var routeId = UniqueRouteId($"{slug}-{operation.Method.ToLowerInvariant()}-{Slugify(operation.UpstreamPath)}", routeIds);
            routes.Add(new RouteInput
            {
                RouteId = routeId,
                ClusterId = clusterId,
                Match = new RouteMatch { Path = publicPath, Methods = [operation.Method] },
                AuthorizationPolicy = SuggestPolicy(operation, defaultPolicy),
                Transforms = PathTransform(publicPath, operation.UpstreamPath),
                Metadata = string.IsNullOrWhiteSpace(operation.OperationId)
                    ? null
                    : new Dictionary<string, string> { [OperationIdMetadata] = operation.OperationId }
            });
        }

        return routes;
    }

    private static List<RouteInput> BuildPrefixRoute(
        string slug,
        string clusterId,
        IReadOnlyList<ImportedOperation> operations,
        string upstreamPrefix,
        string publicPrefix,
        string defaultPolicy,
        List<string> warnings)
    {
        if (operations.Count == 0)
        {
            return [];
        }

        var anonymousCount = operations.Count(operation => operation.IsAnonymous);
        if (anonymousCount > 0)
        {
            warnings.Add(
                $"{anonymousCount} operation(s) allow anonymous access. Prefix mode applies '{defaultPolicy}' to every path; use Operation mode to keep per-operation policies.");
        }

        var publicPath = $"{publicPrefix}/{CatchAllSegment}";
        return
        [
            new RouteInput
            {
                RouteId = $"{slug}-all",
                ClusterId = clusterId,
                Match = new RouteMatch { Path = publicPath },
                AuthorizationPolicy = defaultPolicy,
                Transforms = PathTransform(publicPath, $"{upstreamPrefix}/{CatchAllSegment}")
            }
        ];
    }

    private static List<ImportedOperation> CollectOperations(OpenApiDocument document, string serverBasePath, List<string> warnings)
    {
        var operations = new List<ImportedOperation>();
        foreach (var (path, pathItem) in document.Paths.OrderBy(entry => entry.Key, StringComparer.Ordinal))
        {
            var upstreamPath = TrimTrailingSlash(serverBasePath + EnsureLeadingSlash(path));
            if (IsExcluded(upstreamPath) || IsExcluded(EnsureLeadingSlash(path)))
            {
                warnings.Add($"Skipped {upstreamPath}: internal, health, Swagger, and OpenAPI paths are never published.");
                continue;
            }

            foreach (var (method, operation) in pathItem.Operations ?? [])
            {
                operations.Add(new ImportedOperation(
                    method.Method.ToUpperInvariant(),
                    string.IsNullOrEmpty(upstreamPath) ? "/" : upstreamPath,
                    operation.OperationId,
                    operation.Security is { Count: 0 }));
            }
        }

        return operations;
    }

    private static (string Destination, string BasePath) ResolveServer(OpenApiDocument document, Uri sourceUrl)
    {
        var serverUrl = document.Servers?.FirstOrDefault()?.Url;
        if (!string.IsNullOrWhiteSpace(serverUrl)
            && Uri.TryCreate(serverUrl, UriKind.Absolute, out var absolute)
            && (absolute.Scheme == Uri.UriSchemeHttp || absolute.Scheme == Uri.UriSchemeHttps))
        {
            return (absolute.GetLeftPart(UriPartial.Authority) + "/", TrimTrailingSlash(absolute.AbsolutePath));
        }

        var basePath = !string.IsNullOrWhiteSpace(serverUrl) && serverUrl.StartsWith('/') ? TrimTrailingSlash(serverUrl) : string.Empty;
        return (sourceUrl.GetLeftPart(UriPartial.Authority) + "/", basePath);
    }

    private static string SuggestPolicy(ImportedOperation operation, string defaultPolicy)
    {
        if (operation.IsAnonymous)
        {
            return GatewayPolicyName.Anonymous;
        }

        return operation.UpstreamPath.Contains("/admin/", StringComparison.OrdinalIgnoreCase)
            || operation.UpstreamPath.EndsWith("/admin", StringComparison.OrdinalIgnoreCase)
            ? GatewayPolicyName.TenantPrefix + Tenants.Admin
            : defaultPolicy;
    }

    private static List<Dictionary<string, string>>? PathTransform(string publicPath, string upstreamPath) =>
        string.Equals(publicPath, upstreamPath, StringComparison.Ordinal)
            ? null
            : [new Dictionary<string, string> { [PathPatternTransform] = upstreamPath }];

    private static string CommonPrefix(IEnumerable<string> paths)
    {
        string[]? common = null;
        foreach (var path in paths)
        {
            var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries)
                .TakeWhile(segment => !segment.Contains('{'))
                .ToArray();
            common = common is null
                ? segments
                : common.Zip(segments).TakeWhile(pair => string.Equals(pair.First, pair.Second, StringComparison.OrdinalIgnoreCase)).Select(pair => pair.First).ToArray();
        }

        return common is null || common.Length == 0 ? string.Empty : "/" + string.Join('/', common);
    }

    private static bool IsExcluded(string path) =>
        ExcludedPrefixes.Any(prefix =>
            path.Equals(prefix, StringComparison.OrdinalIgnoreCase)
            || path.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase)
            || (prefix != "/internal" && path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)));

    private static string UniqueRouteId(string candidate, HashSet<string> taken)
    {
        var routeId = candidate.Length > 190 ? candidate[..190].TrimEnd('-') : candidate;
        var unique = routeId;
        for (var suffix = 2; !taken.Add(unique); suffix++)
        {
            unique = $"{routeId}-{suffix}";
        }

        return unique;
    }

    private static string EnsureLeadingSlash(string path) => path.StartsWith('/') ? path : "/" + path;

    private static string TrimTrailingSlash(string path) => path.Length > 1 ? path.TrimEnd('/') : path == "/" ? string.Empty : path;

    private static string? Truncate(string? value, int maxLength) =>
        value is null || value.Length <= maxLength ? value : value[..maxLength];

    private sealed record ImportedOperation(string Method, string UpstreamPath, string? OperationId, bool IsAnonymous);
}
