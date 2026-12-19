using AutoMapper;
using Gateway.Api.Data.Entities;
using Gateway.Api.Services.Clusters;

namespace Gateway.Api.Mapping.Clusters;

public sealed class ClustersProfile : Profile
{
    public ClustersProfile()
    {
        CreateMap<GatewayDestination, DestinationModel>();

        CreateMap<GatewayCluster, ClusterModel>()
            .ForMember(model => model.RouteIds, options => options.MapFrom(cluster => cluster.Routes.Select(route => route.RouteId)));

        CreateMap<GatewayCluster, ClusterSummaryModel>()
            .ForMember(model => model.DestinationCount, options => options.MapFrom(cluster => cluster.Destinations.Count))
            .ForMember(model => model.RouteCount, options => options.MapFrom(cluster => cluster.Routes.Count));

        CreateMap<GatewayDestination, DestinationInput>();

        CreateMap<GatewayCluster, ClusterInput>();

        CreateMap<DestinationInput, GatewayDestination>()
            .ForMember(destination => destination.Id, options => options.Ignore())
            .ForMember(destination => destination.GatewayClusterId, options => options.Ignore());

        CreateMap<ClusterInput, GatewayCluster>()
            .ForMember(cluster => cluster.Id, options => options.Ignore())
            .ForMember(cluster => cluster.Api, options => options.Ignore())
            .ForMember(cluster => cluster.Destinations, options => options.Ignore())
            .ForMember(cluster => cluster.Routes, options => options.Ignore())
            .ForMember(cluster => cluster.ConfigVersion, options => options.Ignore())
            .ForMember(cluster => cluster.CreatedAt, options => options.Ignore())
            .ForMember(cluster => cluster.CreatedBy, options => options.Ignore())
            .ForMember(cluster => cluster.UpdatedAt, options => options.Ignore())
            .ForMember(cluster => cluster.UpdatedBy, options => options.Ignore());
    }
}
