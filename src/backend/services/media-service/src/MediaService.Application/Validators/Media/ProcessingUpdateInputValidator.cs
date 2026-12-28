using FluentValidation;
using MediaService.Application.Models.Media;
using MediaService.Domain.Enums.Media;

namespace MediaService.Application.Validators.Media;

public sealed class ProcessingUpdateInputValidator : AbstractValidator<ProcessingUpdateInput>
{
    public ProcessingUpdateInputValidator()
    {
        RuleFor(input => input.Status)
            .Must(status => status is MediaStatus.Processing or MediaStatus.Ready or MediaStatus.Failed)
            .WithMessage("Status must be Processing, Ready, or Failed.");
        RuleFor(input => input.FailureReason)
            .NotEmpty()
            .When(input => input.Status == MediaStatus.Failed);
    }
}
