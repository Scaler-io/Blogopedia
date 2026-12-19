using Asp.Versioning;
using AutoMapper;
using Blogopedia.Contracts.Http;
using Blogopedia.Hosting;
using Gateway.Api.Configuration;
using Gateway.Api.Contracts.V1.Subscriptions;
using Gateway.Api.Data.Entities;
using Gateway.Api.OpenApi.Examples.V1.Subscriptions;
using Gateway.Api.Services.Subscriptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gateway.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/gateway/subscriptions")]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
public sealed class SubscriptionsController(ISubscriptionService subscriptionService, IMapper mapper) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = GatewayAuthorizationPolicies.ConfigRead)]
    [ProducesResponseType(typeof(PagedResponse<SubscriptionSummaryResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(
        [FromQuery] SubscriptionStatus? status,
        [FromQuery] Guid? apiId,
        [FromQuery] string? search,
        [FromQuery] PagingQuery paging,
        CancellationToken cancellationToken)
    {
        var page = await subscriptionService.ListAsync(status, apiId, search, paging, cancellationToken);
        return Ok(mapper.Map<PagedResponse<SubscriptionSummaryResponse>>(page));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = GatewayAuthorizationPolicies.ConfigRead)]
    [OpenApiResponseExample(StatusCodes.Status200OK, typeof(SubscriptionResponseExample))]
    [ProducesResponseType(typeof(SubscriptionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var result = await subscriptionService.GetAsync(id, cancellationToken);
        return this.OkOrFailure(result.Map(subscription => mapper.Map<SubscriptionResponse>(subscription)));
    }

    [HttpPost]
    [Authorize(Policy = GatewayAuthorizationPolicies.SubscriptionManage)]
    [OpenApiRequestExample(typeof(SubscriptionRequestExample))]
    [OpenApiResponseExample(StatusCodes.Status201Created, typeof(SubscriptionCreatedResponseExample))]
    [ProducesResponseType(typeof(SubscriptionCreatedResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create(SubscriptionRequest request, CancellationToken cancellationToken)
    {
        var result = await subscriptionService.CreateAsync(mapper.Map<SubscriptionInput>(request), cancellationToken);
        return this.CreatedOrFailure(
            result.Map(created => mapper.Map<SubscriptionCreatedResponse>(created)),
            nameof(Get),
            created => new { id = created.Subscription.Id, version = "1" });
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = GatewayAuthorizationPolicies.SubscriptionManage)]
    [OpenApiRequestExample(typeof(SubscriptionRequestExample))]
    [OpenApiResponseExample(StatusCodes.Status200OK, typeof(SubscriptionResponseExample))]
    [ProducesResponseType(typeof(SubscriptionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Update(Guid id, SubscriptionRequest request, CancellationToken cancellationToken)
    {
        var result = await subscriptionService.UpdateAsync(id, mapper.Map<SubscriptionInput>(request), cancellationToken);
        return this.OkOrFailure(result.Map(subscription => mapper.Map<SubscriptionResponse>(subscription)));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = GatewayAuthorizationPolicies.SubscriptionManage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        this.NoContentOrFailure(await subscriptionService.DeleteAsync(id, cancellationToken));

    [HttpPut("{id:guid}/apis")]
    [Authorize(Policy = GatewayAuthorizationPolicies.SubscriptionManage)]
    [OpenApiResponseExample(StatusCodes.Status200OK, typeof(SubscriptionResponseExample))]
    [ProducesResponseType(typeof(SubscriptionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> SetApis(Guid id, SubscriptionApisRequest request, CancellationToken cancellationToken)
    {
        var result = await subscriptionService.SetApisAsync(id, mapper.Map<SubscriptionApisInput>(request), cancellationToken);
        return this.OkOrFailure(result.Map(subscription => mapper.Map<SubscriptionResponse>(subscription)));
    }

    [HttpPost("{id:guid}/keys/{slot}/regenerate")]
    [Authorize(Policy = GatewayAuthorizationPolicies.SubscriptionManage)]
    [OpenApiResponseExample(StatusCodes.Status200OK, typeof(SubscriptionKeySecretResponseExample))]
    [ProducesResponseType(typeof(SubscriptionKeySecretResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegenerateKey(Guid id, SubscriptionKeySlot slot, CancellationToken cancellationToken)
    {
        var result = await subscriptionService.RegenerateKeyAsync(id, slot, cancellationToken);
        return this.OkOrFailure(result.Map(secret => mapper.Map<SubscriptionKeySecretResponse>(secret)));
    }

    [HttpPost("{id:guid}/suspend")]
    [Authorize(Policy = GatewayAuthorizationPolicies.SubscriptionManage)]
    [ProducesResponseType(typeof(SubscriptionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public Task<IActionResult> Suspend(Guid id, CancellationToken cancellationToken) =>
        SetStatusAsync(id, SubscriptionStatus.Suspended, cancellationToken);

    [HttpPost("{id:guid}/activate")]
    [Authorize(Policy = GatewayAuthorizationPolicies.SubscriptionManage)]
    [ProducesResponseType(typeof(SubscriptionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public Task<IActionResult> Activate(Guid id, CancellationToken cancellationToken) =>
        SetStatusAsync(id, SubscriptionStatus.Active, cancellationToken);

    [HttpPost("{id:guid}/revoke")]
    [Authorize(Policy = GatewayAuthorizationPolicies.SubscriptionManage)]
    [ProducesResponseType(typeof(SubscriptionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public Task<IActionResult> Revoke(Guid id, CancellationToken cancellationToken) =>
        SetStatusAsync(id, SubscriptionStatus.Revoked, cancellationToken);

    private async Task<IActionResult> SetStatusAsync(Guid id, SubscriptionStatus status, CancellationToken cancellationToken)
    {
        var result = await subscriptionService.SetStatusAsync(id, status, cancellationToken);
        return this.OkOrFailure(result.Map(subscription => mapper.Map<SubscriptionResponse>(subscription)));
    }
}
