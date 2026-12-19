using Asp.Versioning;
using AutoMapper;
using Blogopedia.Contracts.Http;
using Blogopedia.Hosting;
using Gateway.Api.Configuration;
using Gateway.Api.Contracts.V1.Routes;
using Gateway.Api.OpenApi.Examples.V1.Routes;
using Gateway.Api.Services.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gateway.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/gateway/apis/{apiId:guid}/routes")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
public sealed class RoutesController(IRouteService routeService, IMapper mapper) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = GatewayAuthorizationPolicies.ConfigRead)]
    [ProducesResponseType(typeof(List<RouteResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> List(Guid apiId, CancellationToken cancellationToken)
    {
        var result = await routeService.ListAsync(apiId, cancellationToken);
        return this.OkOrFailure(result.Map(routes => mapper.Map<List<RouteResponse>>(routes)));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = GatewayAuthorizationPolicies.ConfigRead)]
    [OpenApiResponseExample(StatusCodes.Status200OK, typeof(RouteResponseExample))]
    [ProducesResponseType(typeof(RouteResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid apiId, Guid id, CancellationToken cancellationToken)
    {
        var result = await routeService.GetAsync(apiId, id, cancellationToken);
        return this.OkOrFailure(result.Map(route => mapper.Map<RouteResponse>(route)));
    }

    [HttpPost]
    [Authorize(Policy = GatewayAuthorizationPolicies.ApiManage)]
    [OpenApiRequestExample(typeof(RouteRequestExample))]
    [OpenApiResponseExample(StatusCodes.Status201Created, typeof(RouteResponseExample))]
    [ProducesResponseType(typeof(RouteResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create(Guid apiId, RouteRequest request, CancellationToken cancellationToken)
    {
        var result = await routeService.CreateAsync(apiId, mapper.Map<RouteInput>(request), cancellationToken);
        return this.CreatedOrFailure(
            result.Map(route => mapper.Map<RouteResponse>(route)),
            nameof(Get),
            route => new { apiId, id = route.Id, version = "1" });
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = GatewayAuthorizationPolicies.ApiManage)]
    [OpenApiRequestExample(typeof(RouteRequestExample))]
    [OpenApiResponseExample(StatusCodes.Status200OK, typeof(RouteResponseExample))]
    [ProducesResponseType(typeof(RouteResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Update(Guid apiId, Guid id, RouteRequest request, CancellationToken cancellationToken)
    {
        var result = await routeService.UpdateAsync(apiId, id, mapper.Map<RouteInput>(request), cancellationToken);
        return this.OkOrFailure(result.Map(route => mapper.Map<RouteResponse>(route)));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = GatewayAuthorizationPolicies.ApiManage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid apiId, Guid id, CancellationToken cancellationToken) =>
        this.NoContentOrFailure(await routeService.DeleteAsync(apiId, id, cancellationToken));
}
