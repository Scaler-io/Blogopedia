using Blogopedia.Contracts.Http;
using Gateway.Api.Services.Apis;

namespace Gateway.Api.Services.Import;

public interface IImportService
{
    Task<Result<ImportDraftModel>> PreviewAsync(ImportPreviewInput input, CancellationToken cancellationToken);

    Task<Result<ApiDetailModel>> SaveAsync(ImportDraftModel draft, CancellationToken cancellationToken);

    Task<Result<ReimportDiffModel>> ReimportAsync(Guid apiId, ReimportInput input, CancellationToken cancellationToken);
}
