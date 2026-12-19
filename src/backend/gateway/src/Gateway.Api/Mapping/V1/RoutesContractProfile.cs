using AutoMapper;
using Gateway.Api.Contracts.V1.Routes;
using Gateway.Api.Services.Routes;

namespace Gateway.Api.Mapping.V1;

public sealed class RoutesContractProfile : Profile
{
    public RoutesContractProfile()
    {
        CreateMap<RouteRequest, RouteInput>().ReverseMap();
        CreateMap<RouteModel, RouteResponse>();
    }
}
