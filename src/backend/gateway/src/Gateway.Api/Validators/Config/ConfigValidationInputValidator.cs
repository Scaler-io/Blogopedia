using FluentValidation;
using Gateway.Api.Services.Config;
using Gateway.Api.Validators.Clusters;
using Gateway.Api.Validators.Routes;

namespace Gateway.Api.Validators.Config;

public sealed class ConfigValidationInputValidator : AbstractValidator<ConfigValidationInput>
{
    public ConfigValidationInputValidator()
    {
        RuleFor(input => input.Routes).NotNull();
        RuleFor(input => input.Clusters).NotNull();
        RuleForEach(input => input.Routes).SetValidator(new RouteInputValidator());
        RuleForEach(input => input.Clusters).SetValidator(new ClusterInputValidator());
    }
}
