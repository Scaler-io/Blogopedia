using FluentValidation;
using Gateway.Api.Services.Import;

namespace Gateway.Api.Validators.Import;

public sealed class ReimportInputValidator : AbstractValidator<ReimportInput>
{
    public ReimportInputValidator()
    {
        RuleFor(input => input.RouteMode).IsInEnum();
        RuleFor(input => input.PathPrefix).PathPrefix();
        RuleFor(input => input.DefaultAuthPolicy).AuthorizationPolicy();
    }
}
