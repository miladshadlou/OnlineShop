using FluentValidation;
using OnlineShop.Application.DTOs.Authentication;

namespace OnlineShop.Application.Features.Authentication.Validators;

public class LoginRequestDtoValidator : AbstractValidator<LoginRequestDto>
{
    public LoginRequestDtoValidator()
    {
        // Identifier Validation
        RuleFor(x => x.Identifier)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("شناسه ورود الزامی است.")
            .MaximumLength(256)
            .WithMessage("شناسه ورود نمی‌تواند بیشتر از 256 کاراکتر باشد.");

        // Password Validation
        RuleFor(x => x.Password)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("رمز عبور الزامی است.");

    }
}
