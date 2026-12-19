using AutoMapper;
using Gateway.Api.Contracts.V1.Apis;
using Gateway.Api.Services.Apis;

namespace Gateway.Api.Mapping.V1;

public sealed class ApisContractProfile : Profile
{
    public ApisContractProfile()
    {
        CreateMap<ApiRequest, ApiInput>().ReverseMap();
        CreateMap<ApiSummaryModel, ApiSummaryResponse>();
        CreateMap<ApiDetailModel, ApiDetailResponse>();
    }
}
