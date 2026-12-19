using Asp.Versioning;
using AutoMapper;
using Blogopedia.Contracts.Http;
using Blogopedia.Hosting;
using Gateway.Api.Configuration;
using Gateway.Api.Contracts.V1.Apis;
using Gateway.Api.Contracts.V1.Subscriptions;
using Gateway.Api.Data.Entities;
using Gateway.Api.OpenApi.Examples.V1.Apis;
using Gateway.Api.Services.Apis;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gateway.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/gateway/apis")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
public sealed class ApisController(IApiService apiService, IMapper mapper) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = GatewayAuthorizationPolicies.ConfigRead)]
    [OpenApiResponseExample(StatusCodes.Status200OK, typeof(ApiSummaryPageExample))]
    [ProducesResponseType(typeof(PagedResponse<ApiSummaryResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(
        [FromQuery] ApiStatus? status,
        [FromQuery] string? search,
        [FromQuery] PagingQuery paging,
        CancellationToken cancellationToken)
    {
        var page = await apiService.ListAsync(status, search, paging, cancellationToken);
        return Ok(mapper.Map<PagedResponse<ApiSummaryResponse>>(page));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = GatewayAuthorizationPolicies.ConfigRead)]
    [OpenApiResponseExample(StatusCodes.Status200OK, typeof(ApiDetailResponseExample))]
    [ProducesResponseType(typeof(ApiDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var result = await apiService.GetAsync(id, cancellationToken);
        return this.OkOrFailure(result.Map(api => mapper.Map<ApiDetailResponse>(api)));
    }

    [HttpGet("{id:guid}/subscriptions")]
    [Authorize(Policy = GatewayAuthorizationPolicies.ConfigRead)]
    [ProducesResponseType(typeof(List<SubscriptionSummaryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListSubscriptions(Guid id, CancellationToken cancellationToken)
    {
        var result = await apiService.ListSubscriptionsAsync(id, cancellationToken);
        return this.OkOrFailure(result.Map(subscriptions => mapper.Map<List<SubscriptionSummaryResponse>>(subscriptions)));
    }

    [HttpPost]
    [Authorize(Policy = GatewayAuthorizationPolicies.ApiManage)]
    [OpenApiRequestExample(typeof(ApiRequestExample))]
    [OpenApiResponseExample(StatusCodes.Status201Created, typeof(ApiDetailResponseExample))]
    [ProducesResponseType(typeof(ApiDetailResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create(ApiRequest request, CancellationToken cancellationToken)
    {
        var result = await apiService.CreateAsync(mapper.Map<ApiInput>(request), cancellationToken);
        return this.CreatedOrFailure(
            result.Map(api => mapper.Map<ApiDetailResponse>(api)),
            nameof(Get),
            api => new { id = api.Id, version = "1" });
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = GatewayAuthorizationPolicies.ApiManage)]
    [OpenApiRequestExample(typeof(ApiRequestExample))]
    [OpenApiResponseExample(StatusCodes.Status200OK, typeof(ApiDetailResponseExample))]
    [ProducesResponseType(typeof(ApiDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Update(Guid id, ApiRequest request, CancellationToken cancellationToken)
    {
        var result = await apiService.UpdateAsync(id, mapper.Map<ApiInput>(request), cancellationToken);
        return this.OkOrFailure(result.Map(api => mapper.Map<ApiDetailResponse>(api)));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = GatewayAuthorizationPolicies.ApiManage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        this.NoContentOrFailure(await apiService.DeleteAsync(id, cancellationToken));

    [HttpPost("{id:guid}/publish")]
    [Authorize(Policy = GatewayAuthorizationPolicies.ApiManage)]
    [OpenApiResponseExample(StatusCodes.Status200OK, typeof(ApiDetailResponseExample))]
    [ProducesResponseType(typeof(ApiDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Publish(Guid id, CancellationToken cancellationToken)
    {
        var result = await apiService.PublishAsync(id, cancellationToken);
        return this.OkOrFailure(result.Map(api => mapper.Map<ApiDetailResponse>(api)));
    }

    [HttpPost("{id:guid}/disable")]
    [Authorize(Policy = GatewayAuthorizationPolicies.ApiManage)]
    [ProducesResponseType(typeof(ApiDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Disable(Guid id, CancellationToken cancellationToken)
    {
        var result = await apiService.DisableAsync(id, cancellationToken);
        return this.OkOrFailure(result.Map(api => mapper.Map<ApiDetailResponse>(api)));
    }
}
