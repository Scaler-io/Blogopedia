using FluentValidation;
using Gateway.Api.Services.Subscriptions;

namespace Gateway.Api.Validators.Subscriptions;

public sealed class SubscriptionApisInputValidator : AbstractValidator<SubscriptionApisInput>
{
    public SubscriptionApisInputValidator()
    {
        RuleFor(input => input.ApiIds).NotNull();
        RuleFor(input => input.ApiIds)
            .Must(apiIds => apiIds.Distinct().Count() == apiIds.Count)
            .WithMessage("API ids must be unique.")
            .When(input => input.ApiIds is not null);
    }
}
