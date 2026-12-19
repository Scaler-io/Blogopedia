using Asp.Versioning;
using AutoMapper;
using Blogopedia.Contracts.Http;
using Blogopedia.Hosting;
using Gateway.Api.Configuration;
using Gateway.Api.Contracts.V1.Clusters;
using Gateway.Api.OpenApi.Examples.V1.Clusters;
using Gateway.Api.Services.Clusters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gateway.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/gateway/clusters")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
public sealed class ClustersController(IClusterService clusterService, IMapper mapper) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = GatewayAuthorizationPolicies.ConfigRead)]
    [ProducesResponseType(typeof(PagedResponse<ClusterSummaryResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List([FromQuery] string? search, [FromQuery] PagingQuery paging, CancellationToken cancellationToken)
    {
        var page = await clusterService.ListAsync(search, paging, cancellationToken);
        return Ok(mapper.Map<PagedResponse<ClusterSummaryResponse>>(page));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = GatewayAuthorizationPolicies.ConfigRead)]
    [OpenApiResponseExample(StatusCodes.Status200OK, typeof(ClusterResponseExample))]
    [ProducesResponseType(typeof(ClusterResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var result = await clusterService.GetAsync(id, cancellationToken);
        return this.OkOrFailure(result.Map(cluster => mapper.Map<ClusterResponse>(cluster)));
    }

    [HttpPost]
    [Authorize(Policy = GatewayAuthorizationPolicies.ApiManage)]
    [OpenApiRequestExample(typeof(ClusterRequestExample))]
    [OpenApiResponseExample(StatusCodes.Status201Created, typeof(ClusterResponseExample))]
    [ProducesResponseType(typeof(ClusterResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create(ClusterRequest request, CancellationToken cancellationToken)
    {
        var result = await clusterService.CreateAsync(mapper.Map<ClusterInput>(request), cancellationToken);
        return this.CreatedOrFailure(
            result.Map(cluster => mapper.Map<ClusterResponse>(cluster)),
            nameof(Get),
            cluster => new { id = cluster.Id, version = "1" });
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = GatewayAuthorizationPolicies.ApiManage)]
    [OpenApiRequestExample(typeof(ClusterRequestExample))]
    [OpenApiResponseExample(StatusCodes.Status200OK, typeof(ClusterResponseExample))]
    [ProducesResponseType(typeof(ClusterResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Update(Guid id, ClusterRequest request, CancellationToken cancellationToken)
    {
        var result = await clusterService.UpdateAsync(id, mapper.Map<ClusterInput>(request), cancellationToken);
        return this.OkOrFailure(result.Map(cluster => mapper.Map<ClusterResponse>(cluster)));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = GatewayAuthorizationPolicies.ApiManage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        this.NoContentOrFailure(await clusterService.DeleteAsync(id, cancellationToken));
}
