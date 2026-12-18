namespace IdentityServer.Host.Areas.Admin.Pages.Identity;

public sealed record ScopeChecksModel(
    string FieldName,
    string Legend,
    IReadOnlyList<string> Choices,
    IReadOnlyCollection<string> Selected,
    bool Enabled,
    string? Hint = null,
    string? IdPrefix = null,
    bool ShowError = true);
