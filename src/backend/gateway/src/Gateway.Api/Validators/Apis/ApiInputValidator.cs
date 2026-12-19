using FluentValidation;
using Gateway.Api.Services.Apis;

namespace Gateway.Api.Validators.Apis;

public sealed class ApiInputValidator : AbstractValidator<ApiInput>
{
    public ApiInputValidator()
    {
        RuleFor(input => input.Name).NotEmpty().MaximumLength(200);
        RuleFor(input => input.Slug).Slug();
        RuleFor(input => input.Description).MaximumLength(2000);
        RuleFor(input => input.OpenApiUrl).AbsoluteHttpUrl();
        RuleFor(input => input.BasePath).PathPrefix();
    }
}
