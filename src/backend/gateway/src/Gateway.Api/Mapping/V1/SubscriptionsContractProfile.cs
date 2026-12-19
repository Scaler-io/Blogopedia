using AutoMapper;
using Gateway.Api.Contracts.V1.Subscriptions;
using Gateway.Api.Services.Subscriptions;

namespace Gateway.Api.Mapping.V1;

public sealed class SubscriptionsContractProfile : Profile
{
    public SubscriptionsContractProfile()
    {
        CreateMap<SubscriptionRequest, SubscriptionInput>();
        CreateMap<SubscriptionApisRequest, SubscriptionApisInput>();
        CreateMap<SubscriptionApiModel, SubscriptionApiResponse>();
        CreateMap<SubscriptionKeyModel, SubscriptionKeyResponse>();
        CreateMap<SubscriptionModel, SubscriptionResponse>();
        CreateMap<SubscriptionSummaryModel, SubscriptionSummaryResponse>();
        CreateMap<SubscriptionCreatedModel, SubscriptionCreatedResponse>();
        CreateMap<SubscriptionKeySecretModel, SubscriptionKeySecretResponse>();
    }
}
