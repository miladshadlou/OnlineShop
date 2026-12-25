using FluentValidation;
using OnlineShop.Application.DTOs.Authentication;

namespace OnlineShop.Application.Features.Authentication.Validators;

public sealed class RefreshTokenRequestDtoValidator
    : AbstractValidator<RefreshTokenRequestDto>
{
    public RefreshTokenRequestDtoValidator()
    {
        RuleFor(x => x.RefreshToken)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("رفرش توکن الزامی است.")
            .Length(43)
            .WithMessage("فرمت رفرش توکن معتبر نیست.")
            .Matches("^[A-Za-z0-9_-]{43}$")
            .WithMessage("فرمت رفرش توکن معتبر نیست.");
    }
}