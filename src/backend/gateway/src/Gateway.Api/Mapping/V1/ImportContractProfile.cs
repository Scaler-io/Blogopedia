using AutoMapper;
using Gateway.Api.Contracts.V1.Import;
using Gateway.Api.Services.Import;

namespace Gateway.Api.Mapping.V1;

public sealed class ImportContractProfile : Profile
{
    public ImportContractProfile()
    {
        CreateMap<ImportPreviewRequest, ImportPreviewInput>();
        CreateMap<ReimportRequest, ReimportInput>();
        CreateMap<ImportDraftRequest, ImportDraftModel>();
        CreateMap<ImportDraftModel, ImportDraftResponse>();
        CreateMap<ReimportDiffModel, ReimportDiffResponse>();
    }
}
