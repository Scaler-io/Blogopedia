using System.Text.RegularExpressions;
using FluentValidation;
using Gateway.Api.Services.Authorization;

namespace Gateway.Api.Validators;

public static partial class GatewayValidationRules
{
    public static readonly IReadOnlyList<string> ReservedPathPrefixes =
    [
        "/api/v1/gateway",
        "/health",
        "/swagger",
        "/openapi"
    ];

    public static IRuleBuilderOptions<T, string> Slug<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(100).Matches(SlugPattern()).WithMessage("Use lowercase letters, digits, and single hyphens.");

    public static IRuleBuilderOptions<T, string> ConfigId<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(200).Matches(ConfigIdPattern()).WithMessage("Use letters, digits, dots, hyphens, and underscores.");

    public static IRuleBuilderOptions<T, string?> AbsoluteHttpUrl<T>(this IRuleBuilder<T, string?> rule) =>
        rule.MaximumLength(2048).Must(BeAbsoluteHttpUrl).WithMessage("Must be an absolute http or https URL.");

    public static IRuleBuilderOptions<T, string?> AuthorizationPolicy<T>(this IRuleBuilder<T, string?> rule) =>
        rule.MaximumLength(500).Must(GatewayPolicyName.IsValid)
            .WithMessage("Use anonymous, default, tenant:<admin|user>, or tenant:<tenant>|perm:<permission> with a known permission.");

    public static IRuleBuilderOptions<T, string?> PathPrefix<T>(this IRuleBuilder<T, string?> rule) =>
        rule.MaximumLength(500)
            .Must(path => path is null || (path.StartsWith('/') && !path.Contains("{", StringComparison.Ordinal)))
            .WithMessage("Must start with '/' and cannot contain route parameters.")
            .Must(path => path is null || !IsReserved(path))
            .WithMessage("Paths under the Gateway management, health, Swagger, and OpenAPI prefixes are reserved.");

    public static bool BeAbsoluteHttpUrl(string? value) =>
        value is null
        || (Uri.TryCreate(value, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps));

    public static bool IsReserved(string path)
    {
        var normalized = path.Trim().ToLowerInvariant();
        return ReservedPathPrefixes.Any(prefix =>
            normalized == prefix
            || normalized.StartsWith(prefix + "/", StringComparison.Ordinal)
            || normalized.StartsWith(prefix + "{", StringComparison.Ordinal));
    }

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex SlugPattern();

    [GeneratedRegex("^[A-Za-z0-9._-]+$")]
    private static partial Regex ConfigIdPattern();
}
