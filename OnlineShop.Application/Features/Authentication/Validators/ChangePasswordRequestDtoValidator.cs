using FluentValidation;
using OnlineShop.Application.DTOs.Authentication;

namespace OnlineShop.Application.Features.Authentication.Validators;

public sealed class ChangePasswordRequestDtoValidator
    : AbstractValidator<ChangePasswordRequestDto>
{
    public ChangePasswordRequestDtoValidator()
    {
        RuleFor(x => x.CurrentPassword)
            .NotEmpty()
            .WithMessage("رمز عبور فعلی الزامی است.");

        RuleFor(x => x.NewPassword)
            .NotEmpty()
            .WithMessage("رمز عبور جدید الزامی است.");

        RuleFor(x => x.ConfirmNewPassword)
            .NotEmpty()
            .WithMessage("تکرار رمز عبور جدید الزامی است.")
            .Equal(x => x.NewPassword)
            .WithMessage("رمز عبور جدید و تکرار آن یکسان نیست.");
    }
}