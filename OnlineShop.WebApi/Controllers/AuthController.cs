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
    private readonly ILogger<AuthController> _logger;
    private readonly ResetPasswordCommandHandler _resetPasswordHandler;
    private readonly IValidator<ResetPasswordRequestDto> _resetPasswordValidator;

    public AuthController(
        RegisterUserCommandHandler registerHandler,
        LoginUserCommandHandler loginHandler,
        IValidator<RegisterRequestDto> registerValidator,
        IValidator<LoginRequestDto> loginValidator,
        ChangePasswordCommandHandler changePasswordHandler,
        IValidator<ChangePasswordRequestDto> changePasswordValidator,
        ForgotPasswordCommandHandler forgotPasswordHandler,
        IValidator<ForgotPasswordRequestDto> forgotPasswordValidator,
        ILogger<AuthController> logger,
        ResetPasswordCommandHandler resetPasswordHandler,
        IValidator<ResetPasswordRequestDto> resetPasswordValidator)
    {
        _registerHandler = registerHandler;
        _loginHandler = loginHandler;
        _registerValidator = registerValidator;
        _loginValidator = loginValidator;
        _changePasswordHandler = changePasswordHandler;
        _changePasswordValidator = changePasswordValidator;
        _forgotPasswordHandler = forgotPasswordHandler;
        _forgotPasswordValidator = forgotPasswordValidator;
        _logger = logger;
        _resetPasswordHandler = resetPasswordHandler;
        _resetPasswordValidator = resetPasswordValidator;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequestDto request,
        CancellationToken cancellationToken)
    {
        // Validate request
        var validationResult = await _registerValidator.ValidateAsync(
            request,
            cancellationToken);

        if (!validationResult.IsValid)
        {
            return CreateValidationErrorResponse(validationResult);
        }

        // Create command
        var command = new RegisterUserCommand(
            request.UserName,
            request.Email,
            request.Password);

        // Execute registration
        var result = await _registerHandler.Handle(
            command,
            cancellationToken);

        // Handle Identity errors
        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                message = "ثبت‌نام انجام نشد.",
                errors = result.Errors
            });
        }

        // Registration successful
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
        // Validate request
        var validationResult = await _loginValidator.ValidateAsync(
            request,
            cancellationToken);

        if (!validationResult.IsValid)
        {
            return CreateValidationErrorResponse(validationResult);
        }

        // Create command
        var command = new LoginUserCommand(
            request.Identifier,
            request.Password);

        try
        {
            // Execute login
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
        // Validate request
        var validationResult = await _changePasswordValidator.ValidateAsync(
            request,
            cancellationToken);

        if (!validationResult.IsValid)
        {
            return CreateValidationErrorResponse(validationResult);
        }

        // Get authenticated user ID
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        // Create command
        var command = new ChangePasswordCommand(
            userId,
            request.CurrentPassword,
            request.NewPassword);

        // Execute password change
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
        // Validate request
        var validationResult = await _forgotPasswordValidator.ValidateAsync(
            request,
            cancellationToken);

        if (!validationResult.IsValid)
        {
            return CreateValidationErrorResponse(validationResult);
        }

        // Create command
        var command = new ForgotPasswordCommand(request.Email);

        try
        {
            // Execute forgot password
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
            // Log the error without exposing account information
            _logger.LogError(
                exception,
                "Password reset request processing failed.");
        }

        // Always return the same response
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
        // Validate request
        var validationResult = await _resetPasswordValidator.ValidateAsync(
            request,
            cancellationToken);

        if (!validationResult.IsValid)
        {
            return CreateValidationErrorResponse(validationResult);
        }

        // Create command
        var command = new ResetPasswordCommand(
            request.Email,
            request.Token,
            request.NewPassword);

        // Execute password reset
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