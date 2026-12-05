using System.IdentityModel.Tokens.Jwt;
using System.Net.Mail;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using TripSplit.Api.DTOs;
using TripSplit.Api.Models;

namespace TripSplit.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser>
        _userManager;

    private readonly IConfiguration
        _configuration;

    private readonly ILogger<AuthController>
        _logger;

    public AuthController(
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration,
        ILogger<AuthController> logger)
    {
        _userManager = userManager;
        _configuration = configuration;
        _logger = logger;
    }

    // POST: api/auth/register
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>>
        Register(RegisterRequest request)
    {
        var displayName =
            request.DisplayName?.Trim()
            ?? string.Empty;

        var email =
            request.Email?.Trim()
                .ToLowerInvariant()
            ?? string.Empty;

        if (string.IsNullOrWhiteSpace(displayName))
        {
            return BadRequest(
                "Введіть ім'я користувача.");
        }

        if (string.IsNullOrWhiteSpace(email) ||
            !IsValidEmail(email))
        {
            return BadRequest(
                "Введіть електронну пошту у правильному форматі.");
        }

        if (string.IsNullOrWhiteSpace(
                request.Password))
        {
            return BadRequest(
                "Введіть пароль.");
        }

        var existingUser =
            await _userManager
                .FindByEmailAsync(email);

        if (existingUser is not null)
        {
            return BadRequest(
                "Ця електронна пошта вже використовується.");
        }

        var user =
            new ApplicationUser
            {
                UserName = email,
                Email = email,
                DisplayName = displayName
            };

        IdentityResult result;

        try
        {
            result =
                await _userManager.CreateAsync(
                    user,
                    request.Password);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Registration failed for {Email}",
                email);

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                "Не вдалося створити акаунт. Спробуйте ще раз.");
        }

        if (!result.Succeeded)
        {
            _logger.LogWarning(
                "Registration rejected for {Email}: {Codes}",
                email,
                string.Join(
                    ",",
                    result.Errors.Select(error => error.Code)));

            return BadRequest(
                string.Join(
                    " ",
                    result.Errors.Select(DescribeIdentityError)));
        }

        return Ok(
            CreateAuthResponse(user));
    }

    private static bool IsValidEmail(string email)
    {
        try
        {
            var address = new MailAddress(email);
            return address.Address.Equals(
                       email,
                       StringComparison.OrdinalIgnoreCase) &&
                   address.Host.Contains('.', StringComparison.Ordinal);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static string DescribeIdentityError(IdentityError error)
    {
        return error.Code switch
        {
            "PasswordTooShort" =>
                "Пароль має містити щонайменше 6 символів.",
            "PasswordRequiresDigit" =>
                "Пароль має містити хоча б одну цифру.",
            "PasswordRequiresLower" =>
                "Пароль має містити хоча б одну малу літеру.",
            "PasswordRequiresUpper" =>
                "Пароль має містити хоча б одну велику літеру.",
            "PasswordRequiresNonAlphanumeric" =>
                "Пароль має містити хоча б один спеціальний символ.",
            "DuplicateUserName" or "DuplicateEmail" =>
                "Ця електронна пошта вже використовується.",
            "InvalidEmail" or "InvalidUserName" =>
                "Введіть електронну пошту у правильному форматі.",
            _ =>
                "Не вдалося створити акаунт. Перевірте введені дані."
        };
    }

    // POST: api/auth/login
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>>
        Login(LoginRequest request)
    {
        var email =
            request.Email?.Trim()
                .ToLowerInvariant()
            ?? string.Empty;

        var user =
            await _userManager
                .FindByEmailAsync(email);

        if (user is null)
        {
            return Unauthorized(
                "Неправильна електронна адреса або пароль.");
        }

        var passwordValid =
            await _userManager
                .CheckPasswordAsync(
                    user,
                    request.Password);

        if (!passwordValid)
        {
            return Unauthorized(
                "Неправильна електронна адреса або пароль.");
        }

        return Ok(
            CreateAuthResponse(user));
    }

    private AuthResponse CreateAuthResponse(
        ApplicationUser user)
    {
        return new AuthResponse
        {
            UserId = user.Id,

            DisplayName =
                user.DisplayName,

            Email =
                user.Email
                ?? string.Empty,

            Token =
                CreateToken(user)
        };
    }

    private string CreateToken(
        ApplicationUser user)
    {
        var jwtKey =
            _configuration["Jwt:Key"]
            ?? throw new InvalidOperationException(
                "JWT key was not configured.");

        var issuer =
            _configuration["Jwt:Issuer"]
            ?? "TripSplit.Api";

        var audience =
            _configuration["Jwt:Audience"]
            ?? "TripSplit.Mobile";

        var signingKey =
            new SymmetricSecurityKey(
                Convert.FromBase64String(
                    jwtKey));

        var credentials =
            new SigningCredentials(
                signingKey,
                SecurityAlgorithms.HmacSha256);

        var claims =
            new List<Claim>
            {
                new(
                    ClaimTypes.NameIdentifier,
                    user.Id),

                new(
                    ClaimTypes.Email,
                    user.Email
                    ?? string.Empty),

                new(
                    ClaimTypes.Name,
                    user.DisplayName)
            };

        var token =
            new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                expires:
                    DateTime.UtcNow.AddDays(7),
                signingCredentials:
                    credentials);

        return new JwtSecurityTokenHandler()
            .WriteToken(token);
    }
}