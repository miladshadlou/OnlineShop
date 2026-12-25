using FluentValidation;
using OnlineShop.Application.DTOs.Authentication;

namespace OnlineShop.Application.Features.Authentication.Validators;

public sealed class ResetPasswordRequestDtoValidator
    : AbstractValidator<ResetPasswordRequestDto>
{
    public ResetPasswordRequestDtoValidator()
    {
        RuleFor(x => x.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("ایمیل الزامی است.")
            .EmailAddress()
            .WithMessage("فرمت ایمیل معتبر نیست.");

        RuleFor(x => x.Token)
            .NotEmpty()
            .WithMessage("توکن بازیابی الزامی است.");

        RuleFor(x => x.NewPassword)
            .NotEmpty()
            .WithMessage("رمز عبور جدید الزامی است.");

        RuleFor(x => x.ConfirmNewPassword)
            .NotEmpty()
            .WithMessage("تکرار رمز عبور الزامی است.")
            .Equal(x => x.NewPassword)
            .WithMessage("رمز عبور جدید و تکرار آن یکسان نیست.");
    }
}