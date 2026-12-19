using Asp.Versioning;
using AutoMapper;
using Blogopedia.Contracts.Http;
using Blogopedia.Hosting;
using Gateway.Api.Configuration;
using Gateway.Api.Contracts.V1.Apis;
using Gateway.Api.Contracts.V1.Import;
using Gateway.Api.OpenApi.Examples.V1.Apis;
using Gateway.Api.OpenApi.Examples.V1.Import;
using Gateway.Api.Services.Import;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Gateway.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/gateway/apis")]
[Authorize(Policy = GatewayAuthorizationPolicies.ApiManage)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status403Forbidden)]
public sealed class ImportController(IImportService importService, IMapper mapper) : ControllerBase
{
    [HttpPost("import/preview")]
    [OpenApiRequestExample(typeof(ImportPreviewRequestExample))]
    [OpenApiResponseExample(StatusCodes.Status200OK, typeof(ImportDraftResponseExample))]
    [ProducesResponseType(typeof(ImportDraftResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Preview(ImportPreviewRequest request, CancellationToken cancellationToken)
    {
        var result = await importService.PreviewAsync(mapper.Map<ImportPreviewInput>(request), cancellationToken);
        return this.OkOrFailure(result.Map(draft => mapper.Map<ImportDraftResponse>(draft)));
    }

    [HttpPost("import")]
    [OpenApiResponseExample(StatusCodes.Status201Created, typeof(ApiDetailResponseExample))]
    [ProducesResponseType(typeof(ApiDetailResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Import(ImportDraftRequest request, CancellationToken cancellationToken)
    {
        var result = await importService.SaveAsync(mapper.Map<ImportDraftModel>(request), cancellationToken);
        return this.CreatedOrFailure(
            result.Map(api => mapper.Map<ApiDetailResponse>(api)),
            nameof(ApisController.Get),
            api => new { controller = "Apis", id = api.Id, version = "1" });
    }

    [HttpPost("{id:guid}/reimport")]
    [OpenApiResponseExample(StatusCodes.Status200OK, typeof(ReimportDiffResponseExample))]
    [ProducesResponseType(typeof(ReimportDiffResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Reimport(Guid id, ReimportRequest request, CancellationToken cancellationToken)
    {
        var result = await importService.ReimportAsync(id, mapper.Map<ReimportInput>(request), cancellationToken);
        return this.OkOrFailure(result.Map(diff => mapper.Map<ReimportDiffResponse>(diff)));
    }
}
