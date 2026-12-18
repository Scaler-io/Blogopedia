using Microsoft.AspNetCore.Mvc.ApplicationModels;

namespace IdentityServer.Host.Configuration;

public sealed class IdentityConsoleRouteConvention(bool enabled) : IPageRouteModelConvention
{
    public const string AreaName = "Admin";
    public const string FolderPrefix = "/Identity/";

    public void Apply(PageRouteModel model)
    {
        if (!enabled
            && string.Equals(model.AreaName, AreaName, StringComparison.Ordinal)
            && model.ViewEnginePath.StartsWith(FolderPrefix, StringComparison.Ordinal))
        {
            model.Selectors.Clear();
        }
    }
}
