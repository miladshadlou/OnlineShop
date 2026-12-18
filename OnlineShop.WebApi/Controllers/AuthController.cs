using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

using OnlineShop.Application.DTOs.Authentication;

using OnlineShop.Application.Features.Authentication.Commands.Register;
using OnlineShop.Application.Features.Authentication.Commands.Login;

namespace OnlineShop.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly RegisterUserCommandHandler _registerHandler;
    private readonly LoginUserCommandHandler _loginHandler;

    private readonly IValidator<RegisterRequestDto> _registerValidator;
    private readonly IValidator<LoginRequestDto> _loginValidator;

    public AuthController(
        RegisterUserCommandHandler registerHandler,
        LoginUserCommandHandler loginHandler,
        IValidator<RegisterRequestDto> registerValidator,
        IValidator<LoginRequestDto> loginValidator)
    {
        _registerHandler = registerHandler;
        _loginHandler = loginHandler;
        _registerValidator = registerValidator;
        _loginValidator = loginValidator;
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