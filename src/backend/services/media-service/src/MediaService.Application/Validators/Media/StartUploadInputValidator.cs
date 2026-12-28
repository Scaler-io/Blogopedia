using FluentValidation;
using MediaService.Application.Models.Media;
using MediaService.Domain.Enums.Media;

namespace MediaService.Application.Validators.Media;

public sealed class StartUploadInputValidator : AbstractValidator<StartUploadInput>
{
    public StartUploadInputValidator()
    {
        RuleFor(input => input.Kind).NotEmpty().Must(MediaKind.IsKnown).WithMessage("Kind must be Cover, Attachment, or Avatar.");
        RuleFor(input => input.FileName).NotEmpty().MaximumLength(260);
        RuleFor(input => input.ContentType).NotEmpty().MaximumLength(128);
        RuleFor(input => input.OwnerId).NotEmpty();
        RuleFor(input => input.OwnerTenant).NotEmpty();
    }
}
