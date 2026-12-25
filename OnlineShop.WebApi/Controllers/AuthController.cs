using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

using OnlineShop.Application.DTOs.Authentication;

using OnlineShop.Application.Features.Authentication.Commands.Register;
using OnlineShop.Application.Features.Authentication.Commands.Login;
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

    private readonly RefreshUserCommandHandler _refreshHandler;
    private readonly IValidator<RefreshTokenRequestDto> _refreshValidator;
    private readonly LogoutUserCommandHandler _logoutHandler;

    public AuthController(
        RegisterUserCommandHandler registerHandler,
        LoginUserCommandHandler loginHandler,
        IValidator<RegisterRequestDto> registerValidator,
        IValidator<LoginRequestDto> loginValidator,
        RefreshUserCommandHandler refreshHandler,
        IValidator<RefreshTokenRequestDto> refreshValidator,
        LogoutUserCommandHandler logoutHandler)
    {
        _registerHandler = registerHandler;
        _loginHandler = loginHandler;
        _registerValidator = registerValidator;
        _loginValidator = loginValidator;
        _refreshHandler = refreshHandler;
        _refreshValidator = refreshValidator;
        _logoutHandler = logoutHandler;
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

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh(
        [FromBody] RefreshTokenRequestDto request,
        CancellationToken cancellationToken)
    {
        // Validate request
        var validationResult = await _refreshValidator.ValidateAsync(
            request,
            cancellationToken);

        if (!validationResult.IsValid)
        {
            return CreateValidationErrorResponse(validationResult);
        }

        // Create command
        var command = new RefreshUserCommand(request.RefreshToken);

        try
        {
            // Execute refresh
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
        // Validate request
        var validationResult = await _refreshValidator.ValidateAsync(
            request,
            cancellationToken);

        if (!validationResult.IsValid)
        {
            return CreateValidationErrorResponse(validationResult);
        }

        // Create command
        var command = new LogoutUserCommand(
            request.RefreshToken);

        // Execute logout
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