using FluentValidation;
using Gateway.Api.Services.Import;

namespace Gateway.Api.Validators.Import;

public sealed class ImportPreviewInputValidator : AbstractValidator<ImportPreviewInput>
{
    public ImportPreviewInputValidator()
    {
        RuleFor(input => input.OpenApiUrl).NotEmpty().AbsoluteHttpUrl();
        RuleFor(input => input.Name).NotEmpty().MaximumLength(200);
        RuleFor(input => input.Slug!).Slug().When(input => input.Slug is not null);
        RuleFor(input => input.RouteMode).IsInEnum();
        RuleFor(input => input.PathPrefix).PathPrefix();
        RuleFor(input => input.DefaultAuthPolicy).AuthorizationPolicy();
    }
}
