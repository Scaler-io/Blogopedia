namespace Gateway.Api.Services.Config;

public interface IGatewayConfigService
{
    Task<ConfigStatusModel> GetStatusAsync(CancellationToken cancellationToken);

    EffectiveConfigModel GetEffective();

    Task<ConfigValidationModel> ValidateAsync(ConfigValidationInput input, CancellationToken cancellationToken);

    PolicyCatalogModel GetPolicies();
}
