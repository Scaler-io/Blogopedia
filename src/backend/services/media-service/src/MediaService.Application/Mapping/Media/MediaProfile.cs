using AutoMapper;
using MediaService.Application.Models.Media;
using MediaService.Domain.Entities.Media;

namespace MediaService.Application.Mapping.Media;

public sealed class MediaProfile : Profile
{
    public MediaProfile()
    {
        CreateMap<MediaAsset, MediaAssetModel>()
            .ForMember(model => model.MediaId, options => options.MapFrom(asset => asset.Id.ToString("D")))
            .ForMember(model => model.OriginalUrl, options => options.MapFrom(asset => $"/media/{asset.Id:D}/file"))
            .ForMember(model => model.ThumbnailUrl, options => options.MapFrom(asset =>
                asset.ThumbnailBlobName == null ? null : $"/media/{asset.Id:D}/thumbnail"))
            .ForMember(model => model.CoverUrl, options => options.MapFrom(asset =>
                asset.CoverBlobName == null ? null : $"/media/{asset.Id:D}/file"));
    }
}
