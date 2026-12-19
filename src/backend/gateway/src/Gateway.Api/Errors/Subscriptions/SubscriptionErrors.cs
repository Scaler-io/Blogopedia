using Blogopedia.Contracts.Constants;
using Blogopedia.Contracts.Http;

namespace Gateway.Api.Errors.Subscriptions;

public static class SubscriptionErrors
{
    public const string KeyMissingCode = "gateway.subscription_key_missing";
    public const string KeyInvalidCode = "gateway.subscription_key_invalid";
    public const string NotAuthorizedCode = "gateway.subscription_not_authorized";
    public const string RevokedCode = "gateway.subscription_revoked";

    public static ApiError KeyMissing() =>
        ApiError.Unauthorized($"The {HeaderNames.SubscriptionKey} header is required for this API.", KeyMissingCode);

    public static ApiError KeyInvalid() =>
        ApiError.Unauthorized("The subscription key is not valid.", KeyInvalidCode);

    public static ApiError NotAuthorized() =>
        ApiError.Forbidden("The subscription is not active or does not include this API.", NotAuthorizedCode);

    public static ApiError NotFound(Guid id) => ApiError.NotFound($"Subscription {id} was not found.");

    public static ApiError Revoked(Guid id) =>
        ApiError.Conflict($"Subscription {id} is revoked and cannot be changed.", RevokedCode);

    public static ApiError UnknownApis() => ApiError.Validation(
        [new ErrorDetail { Field = "apiIds", Issue = "One or more APIs do not exist." }]);
}
