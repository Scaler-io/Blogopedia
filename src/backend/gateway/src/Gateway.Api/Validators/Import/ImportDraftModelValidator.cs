using FluentValidation;
using Gateway.Api.Services.Import;
using Gateway.Api.Validators.Apis;
using Gateway.Api.Validators.Clusters;
using Gateway.Api.Validators.Routes;

namespace Gateway.Api.Validators.Import;

public sealed class ImportDraftModelValidator : AbstractValidator<ImportDraftModel>
{
    public ImportDraftModelValidator()
    {
        RuleFor(draft => draft.Api).NotNull().SetValidator(new ApiInputValidator());
        RuleFor(draft => draft.Cluster).NotNull().SetValidator(new ClusterInputValidator());
        RuleFor(draft => draft.Routes).NotEmpty().WithMessage("An import needs at least one route.");
        RuleForEach(draft => draft.Routes).SetValidator(new RouteInputValidator());
        RuleForEach(draft => draft.Routes)
            .Must((draft, route) => string.Equals(route.ClusterId, draft.Cluster.ClusterId, StringComparison.Ordinal))
            .WithMessage("Imported routes must use the imported cluster.")
            .When(draft => draft.Cluster is not null);
        RuleFor(draft => draft.Routes)
            .Must(routes => routes.Select(route => route.RouteId).Distinct(StringComparer.OrdinalIgnoreCase).Count() == routes.Count)
            .WithMessage("Route ids must be unique.")
            .When(draft => draft.Routes is { Count: > 0 });
    }
}
