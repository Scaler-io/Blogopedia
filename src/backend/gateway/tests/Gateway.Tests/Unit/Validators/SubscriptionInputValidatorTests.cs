using Gateway.Api.Services.Subscriptions;
using Gateway.Api.Validators.Subscriptions;
using Gateway.Tests.Fixtures;

namespace Gateway.Tests.Unit.Validators;

[Trait("Category", "Unit")]
public sealed class SubscriptionInputValidatorTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);

    private readonly SubscriptionInputValidator _validator = new(new FixedTimeProvider(Now));

    [Fact]
    public void AcceptsAValidSubscription() =>
        Assert.True(_validator.Validate(Subscription()).IsValid);

    [Fact]
    public void RejectsAnExpiryInThePast()
    {
        var subscription = Subscription();
        subscription.ExpiresAt = Now.AddMinutes(-1);

        Assert.Contains(_validator.Validate(subscription).Errors, error => error.PropertyName == nameof(SubscriptionInput.ExpiresAt));
    }

    [Fact]
    public void RejectsDuplicateApiIds()
    {
        var apiId = Guid.NewGuid();
        var subscription = Subscription();
        subscription.ApiIds = [apiId, apiId];

        Assert.Contains(_validator.Validate(subscription).Errors, error => error.ErrorMessage.Contains("unique"));
    }

    [Fact]
    public void RejectsAnInvalidContactEmail()
    {
        var subscription = Subscription();
        subscription.ContactEmail = "not-an-email";

        Assert.Contains(_validator.Validate(subscription).Errors, error => error.PropertyName == nameof(SubscriptionInput.ContactEmail));
    }

    [Fact]
    public void RequiresAName()
    {
        var subscription = Subscription();
        subscription.Name = " ";

        Assert.Contains(_validator.Validate(subscription).Errors, error => error.PropertyName == nameof(SubscriptionInput.Name));
    }

    private static SubscriptionInput Subscription() => new()
    {
        Name = "Mobile app",
        ContactEmail = "mobile@blogopedia.dev",
        ExpiresAt = Now.AddDays(90),
        ApiIds = [Guid.NewGuid()]
    };
}
