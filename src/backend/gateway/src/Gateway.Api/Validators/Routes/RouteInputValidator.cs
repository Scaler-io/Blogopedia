using FluentValidation;
using Gateway.Api.Services.Proxy;
using Gateway.Api.Services.Routes;

namespace Gateway.Api.Validators.Routes;

public sealed class RouteInputValidator : AbstractValidator<RouteInput>
{
    private static readonly HashSet<string> HttpMethods = new(StringComparer.OrdinalIgnoreCase)
    {
        "GET", "POST", "PUT", "PATCH", "DELETE", "HEAD", "OPTIONS", "TRACE"
    };

    public RouteInputValidator()
    {
        RuleFor(input => input.RouteId).ConfigId();
        RuleFor(input => input.ClusterId).ConfigId();
        RuleFor(input => input.Match).NotNull();
        RuleFor(input => input.Match)
            .Must(match => !string.IsNullOrWhiteSpace(match.Path) || match.Hosts is { Count: > 0 })
            .WithMessage("A route needs a path or at least one host.")
            .When(input => input.Match is not null);
        RuleFor(input => input.Match.Path)
            .Must(path => path!.StartsWith('/'))
            .WithMessage("The path must start with '/'.")
            .Must(path => !GatewayValidationRules.IsReserved(path!))
            .WithMessage("Paths under the Gateway management, health, Swagger, and OpenAPI prefixes are reserved.")
            .When(input => !string.IsNullOrWhiteSpace(input.Match?.Path));
        RuleForEach(input => input.Match.Methods)
            .Must(method => HttpMethods.Contains(method))
            .WithMessage("'{PropertyValue}' is not a supported HTTP method.")
            .When(input => input.Match?.Methods is not null);
        RuleFor(input => input.AuthorizationPolicy).AuthorizationPolicy();
        RuleFor(input => input.CorsPolicy).MaximumLength(100);
        RuleFor(input => input.RateLimiterPolicy).MaximumLength(100);
        RuleFor(input => input.TimeoutPolicy).MaximumLength(100);
        RuleFor(input => input.OutputCachePolicy).MaximumLength(100);
        RuleFor(input => input.Timeout)
            .Must(timeout => timeout > TimeSpan.Zero)
            .WithMessage("The timeout must be positive.")
            .When(input => input.Timeout is not null);
        RuleFor(input => input)
            .Must(input => input.Timeout is null || string.IsNullOrWhiteSpace(input.TimeoutPolicy))
            .WithName("timeout")
            .WithMessage("Set either timeout or timeoutPolicy, not both.");
        RuleFor(input => input.MaxRequestBodySize).GreaterThanOrEqualTo(-1);
        RuleForEach(input => input.Transforms)
            .Must(transform => transform.Count > 0)
            .WithMessage("A transform needs at least one key.")
            .When(input => input.Transforms is not null);
        RuleForEach(input => input.Metadata)
            .Must(entry => !entry.Key.StartsWith(GatewayRouteMetadata.Prefix, StringComparison.OrdinalIgnoreCase))
            .WithMessage($"Metadata keys starting with '{GatewayRouteMetadata.Prefix}' are reserved.")
            .When(input => input.Metadata is not null);
    }
}
