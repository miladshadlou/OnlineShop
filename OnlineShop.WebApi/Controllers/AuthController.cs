
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

using OnlineShop.Application.DTOs.Authentication;

using OnlineShop.Application.Features.Authentication.Commands.Register;
using OnlineShop.Application.Features.Authentication.Commands.Login;
using OnlineShop.Application.Features.Authentication.Commands.ChangePassword;
using OnlineShop.Application.Features.Authentication.Commands.ForgotPassword;
using OnlineShop.Application.Features.Authentication.Commands.ResetPassword;
using OnlineShop.Application.Features.Authentication.Commands.Refresh;
using OnlineShop.Application.Features.Authentication.Commands.Logout;

namespace OnlineShop.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly RegisterUserCommandHandler _registerHandler;
    private readonly LoginUserCommandHandler _loginHandler;

    private readonly IValidator<RegisterRequestDto> _registerValidator;
    private readonly IValidator<LoginRequestDto> _loginValidator;

    private readonly ChangePasswordCommandHandler _changePasswordHandler;
    private readonly IValidator<ChangePasswordRequestDto> _changePasswordValidator;

    private readonly ForgotPasswordCommandHandler _forgotPasswordHandler;
    private readonly IValidator<ForgotPasswordRequestDto> _forgotPasswordValidator;

    private readonly ResetPasswordCommandHandler _resetPasswordHandler;
    private readonly IValidator<ResetPasswordRequestDto> _resetPasswordValidator;

    private readonly RefreshUserCommandHandler _refreshHandler;
    private readonly IValidator<RefreshTokenRequestDto> _refreshValidator;

    private readonly LogoutUserCommandHandler _logoutHandler;

    private readonly ILogger<AuthController> _logger;

    public AuthController(
        RegisterUserCommandHandler registerHandler,
        LoginUserCommandHandler loginHandler,
        IValidator<RegisterRequestDto> registerValidator,
        IValidator<LoginRequestDto> loginValidator,
        ChangePasswordCommandHandler changePasswordHandler,
        IValidator<ChangePasswordRequestDto> changePasswordValidator,
        ForgotPasswordCommandHandler forgotPasswordHandler,
        IValidator<ForgotPasswordRequestDto> forgotPasswordValidator,
        ResetPasswordCommandHandler resetPasswordHandler,
        IValidator<ResetPasswordRequestDto> resetPasswordValidator,
        RefreshUserCommandHandler refreshHandler,
        IValidator<RefreshTokenRequestDto> refreshValidator,
        LogoutUserCommandHandler logoutHandler,
        ILogger<AuthController> logger)
    {
        _registerHandler = registerHandler;
        _loginHandler = loginHandler;
        _registerValidator = registerValidator;
        _loginValidator = loginValidator;

        _changePasswordHandler = changePasswordHandler;
        _changePasswordValidator = changePasswordValidator;

        _forgotPasswordHandler = forgotPasswordHandler;
        _forgotPasswordValidator = forgotPasswordValidator;

        _resetPasswordHandler = resetPasswordHandler;
        _resetPasswordValidator = resetPasswordValidator;

        _refreshHandler = refreshHandler;
        _refreshValidator = refreshValidator;
        _logoutHandler = logoutHandler;

        _logger = logger;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequestDto request,
        CancellationToken cancellationToken)
    {
        var validationResult = await _registerValidator.ValidateAsync(
            request,
            cancellationToken);

        if (!validationResult.IsValid)
        {
            return CreateValidationErrorResponse(validationResult);
        }

        var command = new RegisterUserCommand(
            request.UserName,
            request.Email,
            request.Password);

        var result = await _registerHandler.Handle(
            command,
            cancellationToken);

        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                message = "ثبت‌نام انجام نشد.",
                errors = result.Errors
            });
        }

        return StatusCode(
            StatusCodes.Status201Created,
            new
            {
                message = "ثبت‌نام با موفقیت انجام شد.",
                userId = result.UserId
            });
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequestDto request,
        CancellationToken cancellationToken)
    {
        var validationResult = await _loginValidator.ValidateAsync(
            request,
            cancellationToken);

        if (!validationResult.IsValid)
        {
            return CreateValidationErrorResponse(validationResult);
        }

        var command = new LoginUserCommand(
            request.Identifier,
            request.Password);

        try
        {
            var result = await _loginHandler.Handle(
                command,
                cancellationToken);

            return Ok(result);
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized(new
            {
                message = "شناسه ورود یا رمز عبور صحیح نیست."
            });
        }
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordRequestDto request,
        CancellationToken cancellationToken)
    {
        var validationResult = await _changePasswordValidator.ValidateAsync(
            request,
            cancellationToken);

        if (!validationResult.IsValid)
        {
            return CreateValidationErrorResponse(validationResult);
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var command = new ChangePasswordCommand(
            userId,
            request.CurrentPassword,
            request.NewPassword);

        var result = await _changePasswordHandler.Handle(
            command,
            cancellationToken);

        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                message = "تغییر رمز عبور انجام نشد.",
                errors = result.Errors
            });
        }

        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public IActionResult GetCurrentUser()
    {
        return Ok(new
        {
            userId = User.FindFirstValue(ClaimTypes.NameIdentifier),
            userName = User.Identity?.Name,
            email = User.FindFirstValue(ClaimTypes.Email),
            roles = User.FindAll(ClaimTypes.Role)
                .Select(claim => claim.Value)
                .ToArray()
        });
    }

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ForgotPassword(
        [FromBody] ForgotPasswordRequestDto request,
        CancellationToken cancellationToken)
    {
        var validationResult = await _forgotPasswordValidator.ValidateAsync(
            request,
            cancellationToken);

        if (!validationResult.IsValid)
        {
            return CreateValidationErrorResponse(validationResult);
        }

        var command = new ForgotPasswordCommand(request.Email);

        try
        {
            await _forgotPasswordHandler.Handle(
                command,
                cancellationToken);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Password reset request processing failed.");
        }

        return Ok(new
        {
            message = "اگر حسابی با این ایمیل وجود داشته باشد، لینک بازیابی برای شما ارسال خواهد شد."
        });
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ResetPassword(
        [FromBody] ResetPasswordRequestDto request,
        CancellationToken cancellationToken)
    {
        var validationResult = await _resetPasswordValidator.ValidateAsync(
            request,
            cancellationToken);

        if (!validationResult.IsValid)
        {
            return CreateValidationErrorResponse(validationResult);
        }

        var command = new ResetPasswordCommand(
            request.Email,
            request.Token,
            request.NewPassword);

        var result = await _resetPasswordHandler.Handle(
            command,
            cancellationToken);

        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                message = "درخواست بازنشانی رمز عبور معتبر نیست یا منقضی شده است."
            });
        }

        return NoContent();
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh(
        [FromBody] RefreshTokenRequestDto request,
        CancellationToken cancellationToken)
    {
        var validationResult = await _refreshValidator.ValidateAsync(
            request,
            cancellationToken);

        if (!validationResult.IsValid)
        {
            return CreateValidationErrorResponse(validationResult);
        }

        var command = new RefreshUserCommand(request.RefreshToken);

        try
        {
            var result = await _refreshHandler.Handle(
                command,
                cancellationToken);

            return Ok(result);
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized(new
            {
                message = "رفرش توکن نامعتبر یا منقضی شده است."
            });
        }
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout(
        [FromBody] RefreshTokenRequestDto request,
        CancellationToken cancellationToken)
    {
        var validationResult = await _refreshValidator.ValidateAsync(
            request,
            cancellationToken);

        if (!validationResult.IsValid)
        {
            return CreateValidationErrorResponse(validationResult);
        }

        var command = new LogoutUserCommand(
            request.RefreshToken);

        await _logoutHandler.Handle(
            command,
            cancellationToken);

        return NoContent();
    }

    private BadRequestObjectResult CreateValidationErrorResponse(
        FluentValidation.Results.ValidationResult validationResult)
    {
        var errors = validationResult.Errors
            .GroupBy(error => error.PropertyName)
            .ToDictionary(
                group => group.Key,
                group => group.Select(error => error.ErrorMessage).ToArray());

        var problemDetails = new ValidationProblemDetails(errors)
        {
            Title = "Validation failed.",
            Status = StatusCodes.Status400BadRequest
        };

        return BadRequest(problemDetails);
    }
}
