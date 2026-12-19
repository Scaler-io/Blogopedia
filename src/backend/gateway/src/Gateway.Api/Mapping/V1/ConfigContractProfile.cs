using AutoMapper;
using Gateway.Api.Contracts.V1.Config;
using Gateway.Api.Services.Config;

namespace Gateway.Api.Mapping.V1;

public sealed class ConfigContractProfile : Profile
{
    public ConfigContractProfile()
    {
        CreateMap<ConfigStatusModel, ConfigStatusResponse>();
        CreateMap<EffectiveConfigModel, EffectiveConfigResponse>();
        CreateMap<ConfigValidationRequest, ConfigValidationInput>();
        CreateMap<ConfigValidationModel, ConfigValidationResponse>();
        CreateMap<PolicyCatalogModel, PolicyCatalogResponse>();
    }
}
