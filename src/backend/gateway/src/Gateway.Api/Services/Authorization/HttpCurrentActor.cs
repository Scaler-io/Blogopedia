using Blogopedia.Contracts.Constants;

namespace Gateway.Api.Services.Authorization;

public sealed class HttpCurrentActor(IHttpContextAccessor httpContextAccessor) : ICurrentActor
{
    public const string System = "system";

    public string Name
    {
        get
        {
            var user = httpContextAccessor.HttpContext?.User;
            return user?.FindFirst(ClaimNames.Name)?.Value
                ?? user?.FindFirst(ClaimNames.Email)?.Value
                ?? user?.FindFirst(ClaimNames.Subject)?.Value
                ?? System;
        }
    }
}
