using AutoMapper;
using Gateway.Api.Contracts.V1.Clusters;
using Gateway.Api.Services.Clusters;

namespace Gateway.Api.Mapping.V1;

public sealed class ClustersContractProfile : Profile
{
    public ClustersContractProfile()
    {
        CreateMap<DestinationRequest, DestinationInput>().ReverseMap();
        CreateMap<ClusterRequest, ClusterInput>().ReverseMap();
        CreateMap<DestinationModel, DestinationResponse>();
        CreateMap<ClusterModel, ClusterResponse>();
        CreateMap<ClusterSummaryModel, ClusterSummaryResponse>();
    }
}
