using Asp.Versioning;
using AutoMapper;
using Blogopedia.Contracts.Http;
using Blogopedia.Hosting;
using Gateway.Api.Configuration;
using Gateway.Api.Contracts.V1.Config;
using Gateway.Api.OpenApi.Examples.V1.Config;
using Gateway.Api.Services.Config;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gateway.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/gateway")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
public sealed class ConfigController(IGatewayConfigService configService, IMapper mapper) : ControllerBase
{
    [HttpGet("config/status")]
    [Authorize(Policy = GatewayAuthorizationPolicies.ConfigRead)]
    [OpenApiResponseExample(StatusCodes.Status200OK, typeof(ConfigStatusResponseExample))]
    [ProducesResponseType(typeof(ConfigStatusResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Status(CancellationToken cancellationToken) =>
        Ok(mapper.Map<ConfigStatusResponse>(await configService.GetStatusAsync(cancellationToken)));

    [HttpGet("config/effective")]
    [Authorize(Policy = GatewayAuthorizationPolicies.ConfigRead)]
    [ProducesResponseType(typeof(EffectiveConfigResponse), StatusCodes.Status200OK)]
    public IActionResult Effective() => Ok(mapper.Map<EffectiveConfigResponse>(configService.GetEffective()));

    [HttpPost("config/validate")]
    [Authorize(Policy = GatewayAuthorizationPolicies.ApiManage)]
    [OpenApiResponseExample(StatusCodes.Status200OK, typeof(ConfigValidationResponseExample))]
    [ProducesResponseType(typeof(ConfigValidationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Validate(ConfigValidationRequest request, CancellationToken cancellationToken)
    {
        var result = await configService.ValidateAsync(mapper.Map<ConfigValidationInput>(request), cancellationToken);
        return Ok(mapper.Map<ConfigValidationResponse>(result));
    }

    [HttpGet("policies")]
    [Authorize(Policy = GatewayAuthorizationPolicies.ConfigRead)]
    [OpenApiResponseExample(StatusCodes.Status200OK, typeof(PolicyCatalogResponseExample))]
    [ProducesResponseType(typeof(PolicyCatalogResponse), StatusCodes.Status200OK)]
    public IActionResult Policies() => Ok(mapper.Map<PolicyCatalogResponse>(configService.GetPolicies()));
}
