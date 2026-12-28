using FluentValidation.TestHelper;
using MediaService.Application.Models.Media;
using MediaService.Application.Validators.Media;

namespace MediaService.Tests.Unit.Media;

[Trait("Category", "Unit")]
public sealed class StartUploadInputValidatorTests
{
    private readonly StartUploadInputValidator _validator = new();

    [Fact]
    public void MissingFieldsFailValidation()
    {
        var result = _validator.TestValidate(new StartUploadInput());
        result.ShouldHaveValidationErrorFor(input => input.Kind);
        result.ShouldHaveValidationErrorFor(input => input.FileName);
        result.ShouldHaveValidationErrorFor(input => input.ContentType);
        result.ShouldHaveValidationErrorFor(input => input.OwnerId);
        result.ShouldHaveValidationErrorFor(input => input.OwnerTenant);
    }

    [Fact]
    public void ValidAvatarPasses()
    {
        var result = _validator.TestValidate(new StartUploadInput
        {
            Kind = "Avatar",
            FileName = "me.png",
            ContentType = "image/png",
            SizeBytes = 1200,
            OwnerId = "user-1",
            OwnerTenant = "user"
        });
        result.ShouldNotHaveAnyValidationErrors();
    }
}
