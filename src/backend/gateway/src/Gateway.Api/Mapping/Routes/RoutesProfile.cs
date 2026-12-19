using AutoMapper;
using Gateway.Api.Data.Entities;
using Gateway.Api.Services.Routes;

namespace Gateway.Api.Mapping.Routes;

public sealed class RoutesProfile : Profile
{
    public RoutesProfile()
    {
        CreateMap<GatewayRoute, RouteModel>()
            .ForMember(model => model.ClusterId, options => options.MapFrom(route => route.Cluster!.ClusterId));

        CreateMap<GatewayRoute, RouteInput>()
            .ForMember(input => input.ClusterId, options => options.MapFrom(route => route.Cluster!.ClusterId));

        CreateMap<RouteInput, GatewayRoute>()
            .ForMember(route => route.Id, options => options.Ignore())
            .ForMember(route => route.ApiId, options => options.Ignore())
            .ForMember(route => route.Api, options => options.Ignore())
            .ForMember(route => route.GatewayClusterId, options => options.Ignore())
            .ForMember(route => route.Cluster, options => options.Ignore())
            .ForMember(route => route.ConfigVersion, options => options.Ignore())
            .ForMember(route => route.CreatedAt, options => options.Ignore())
            .ForMember(route => route.CreatedBy, options => options.Ignore())
            .ForMember(route => route.UpdatedAt, options => options.Ignore())
            .ForMember(route => route.UpdatedBy, options => options.Ignore());
    }
}
