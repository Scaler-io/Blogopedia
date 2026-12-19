using AutoMapper;
using Gateway.Api.Data.Entities;
using Gateway.Api.Services.Apis;

namespace Gateway.Api.Mapping.Apis;

public sealed class ApisProfile : Profile
{
    public ApisProfile()
    {
        CreateMap<GatewayApi, ApiSummaryModel>()
            .ForMember(model => model.RouteCount, options => options.MapFrom(api => api.Routes.Count))
            .ForMember(model => model.ClusterId, options => options.MapFrom(api =>
                api.Clusters.OrderBy(cluster => cluster.ClusterId).Select(cluster => cluster.ClusterId).FirstOrDefault()));

        CreateMap<GatewayApi, ApiDetailModel>();

        CreateMap<ApiInput, GatewayApi>()
            .ForMember(api => api.Id, options => options.Ignore())
            .ForMember(api => api.Status, options => options.Ignore())
            .ForMember(api => api.LastImportedAt, options => options.Ignore())
            .ForMember(api => api.ConfigVersion, options => options.Ignore())
            .ForMember(api => api.CreatedAt, options => options.Ignore())
            .ForMember(api => api.CreatedBy, options => options.Ignore())
            .ForMember(api => api.UpdatedAt, options => options.Ignore())
            .ForMember(api => api.UpdatedBy, options => options.Ignore())
            .ForMember(api => api.RowVersion, options => options.Ignore())
            .ForMember(api => api.Routes, options => options.Ignore())
            .ForMember(api => api.Clusters, options => options.Ignore())
            .ForMember(api => api.Subscriptions, options => options.Ignore());
    }
}
