using FluentValidation;
using OnlineShop.Application.DTOs.Authentication;

namespace OnlineShop.Application.Features.Authentication.Validators;

public class RegisterRequestDtoValidator : AbstractValidator<RegisterRequestDto>
{
    public RegisterRequestDtoValidator()
    {
        // UserName Validation
        RuleFor(x => x.UserName)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("نام کاربری الزامی است.")
            .MinimumLength(3)
            .WithMessage("نام کاربری باید حداقل ۳ کاراکتر باشد.")
            .MaximumLength(30)
            .WithMessage("نام کاربری نمی‌تواند بیشتر از ۳۰ کاراکتر باشد.")
            .Matches("^[a-zA-Z0-9_]+$")
            .WithMessage("نام کاربری فقط می‌تواند شامل حروف انگلیسی، اعداد و _ باشد.");

        // Email Validation
        RuleFor(x => x.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("ایمیل الزامی است.")
            .EmailAddress()
            .WithMessage("فرمت ایمیل معتبر نیست.")
            .MaximumLength(256)
            .WithMessage("ایمیل نمی‌تواند بیشتر از ۲۵۶ کاراکتر باشد.");

        // Password Validation
        RuleFor(x => x.Password)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("رمز عبور الزامی است.")
            .MinimumLength(8)
            .WithMessage("رمز عبور باید حداقل ۸ کاراکتر باشد.")
            .Matches("[0-9]")
            .WithMessage("رمز عبور باید حداقل شامل یک عدد باشد.")
            .Matches("[a-z]")
            .WithMessage("رمز عبور باید حداقل شامل یک حرف کوچک انگلیسی باشد.");

    }
}
