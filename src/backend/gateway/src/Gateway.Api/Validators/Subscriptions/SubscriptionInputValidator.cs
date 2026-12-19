using FluentValidation;
using Gateway.Api.Services.Subscriptions;

namespace Gateway.Api.Validators.Subscriptions;

public sealed class SubscriptionInputValidator : AbstractValidator<SubscriptionInput>
{
    public SubscriptionInputValidator(TimeProvider timeProvider)
    {
        RuleFor(input => input.Name).NotEmpty().MaximumLength(200);
        RuleFor(input => input.Owner).MaximumLength(200);
        RuleFor(input => input.ContactEmail).MaximumLength(320).EmailAddress().When(input => !string.IsNullOrWhiteSpace(input.ContactEmail));
        RuleFor(input => input.Description).MaximumLength(2000);
        RuleFor(input => input.ExpiresAt)
            .Must(expiresAt => expiresAt > timeProvider.GetUtcNow())
            .WithMessage("The expiry must be in the future.")
            .When(input => input.ExpiresAt is not null);
        RuleFor(input => input.ApiIds).NotNull();
        RuleFor(input => input.ApiIds)
            .Must(apiIds => apiIds.Distinct().Count() == apiIds.Count)
            .WithMessage("API ids must be unique.")
            .When(input => input.ApiIds is not null);
    }
}
