using AutoMapper;
using MediaService.Api.Contracts.V1.Media;
using MediaService.Application.Models.Media;
using MediaService.Domain.Enums.Media;

namespace MediaService.Api.Mapping.V1.Media;

public sealed class MediaContractProfile : Profile
{
    public MediaContractProfile()
    {
        CreateMap<StartUploadRequest, StartUploadInput>()
            .ForMember(input => input.OwnerId, options => options.Ignore())
            .ForMember(input => input.OwnerTenant, options => options.Ignore());
        CreateMap<StartAvatarUploadRequest, StartUploadInput>()
            .ForMember(input => input.Kind, options => options.MapFrom(_ => MediaKind.Avatar));
        CreateMap<StartUploadResult, StartUploadResponse>();
        CreateMap<MediaAssetModel, MediaAssetResponse>();
        CreateMap<ProcessingUpdateRequest, ProcessingUpdateInput>();
    }
}
