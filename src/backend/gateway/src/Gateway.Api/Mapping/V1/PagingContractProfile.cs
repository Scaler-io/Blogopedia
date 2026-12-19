using AutoMapper;
using Blogopedia.Contracts.Http;

namespace Gateway.Api.Mapping.V1;

public sealed class PagingContractProfile : Profile
{
    public PagingContractProfile()
    {
        CreateMap(typeof(PagedResponse<>), typeof(PagedResponse<>));
    }
}
