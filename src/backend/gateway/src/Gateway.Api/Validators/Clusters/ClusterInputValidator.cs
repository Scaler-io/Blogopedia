using FluentValidation;
using Gateway.Api.Services.Clusters;

namespace Gateway.Api.Validators.Clusters;

public sealed class ClusterInputValidator : AbstractValidator<ClusterInput>
{
    public ClusterInputValidator()
    {
        RuleFor(input => input.ClusterId).ConfigId();
        RuleFor(input => input.LoadBalancingPolicy).MaximumLength(100);
        RuleFor(input => input.Destinations).NotEmpty().WithMessage("A cluster needs at least one destination.");
        RuleFor(input => input.Destinations)
            .Must(destinations => destinations.Select(destination => destination.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() == destinations.Count)
            .WithMessage("Destination names must be unique.")
            .When(input => input.Destinations is { Count: > 0 });
        RuleForEach(input => input.Destinations).ChildRules(destination =>
        {
            destination.RuleFor(item => item.Name).ConfigId();
            destination.RuleFor(item => item.Address).NotEmpty().AbsoluteHttpUrl();
            destination.RuleFor(item => item.Health).AbsoluteHttpUrl();
            destination.RuleFor(item => item.Host).MaximumLength(500);
        });
    }
}
