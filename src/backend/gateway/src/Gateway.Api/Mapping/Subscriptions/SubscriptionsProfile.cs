using AutoMapper;
using Gateway.Api.Data.Entities;
using Gateway.Api.Services.Subscriptions;

namespace Gateway.Api.Mapping.Subscriptions;

public sealed class SubscriptionsProfile : Profile
{
    public SubscriptionsProfile()
    {
        CreateMap<GatewaySubscriptionApi, SubscriptionApiModel>()
            .ForMember(model => model.Name, options => options.MapFrom(link => link.Api!.Name))
            .ForMember(model => model.Slug, options => options.MapFrom(link => link.Api!.Slug));

        CreateMap<GatewaySubscriptionKey, SubscriptionKeyModel>();

        CreateMap<GatewaySubscription, SubscriptionModel>()
            .ForMember(model => model.Keys, options => options.MapFrom(subscription =>
                subscription.Keys.Where(key => key.RevokedAt == null).OrderBy(key => key.Slot)));

        CreateMap<GatewaySubscription, SubscriptionSummaryModel>()
            .ForMember(model => model.ApiCount, options => options.MapFrom(subscription => subscription.Apis.Count));
    }
}
