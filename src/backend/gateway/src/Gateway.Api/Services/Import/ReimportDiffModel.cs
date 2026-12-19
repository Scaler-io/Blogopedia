using Gateway.Api.Services.Routes;

namespace Gateway.Api.Services.Import;

public sealed class ReimportDiffModel
{
    public Guid ApiId { get; set; }

    public bool Applied { get; set; }

    public List<RouteInput> Added { get; set; } = [];

    public List<RouteModel> Removed { get; set; } = [];

    public List<string> Unchanged { get; set; } = [];

    public List<string> Warnings { get; set; } = [];
}
