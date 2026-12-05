using System.Net.Mail;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TripSplit.Api.DTOs;
using TripSplit.Api.Models;

namespace TripSplit.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/profile")]
public class ProfileController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;

    public ProfileController(
        UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    // GET: api/profile
    [HttpGet]
    public async Task<ActionResult<ProfileResponse>> GetProfile()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user is null)
            return Unauthorized();

        return Ok(ToResponse(user));
    }

    // PUT: api/profile
    [HttpPut]
    public async Task<ActionResult<ProfileResponse>> UpdateProfile(
        UpdateProfileRequest request)
    {
        var user = await _userManager.GetUserAsync(User);

        if (user is null)
            return Unauthorized();

        var displayName =
            request.DisplayName?.Trim()
            ?? string.Empty;

        var email =
            request.Email?.Trim().ToLowerInvariant()
            ?? string.Empty;

        if (string.IsNullOrWhiteSpace(displayName))
        {
            return BadRequest(
                "Введіть ім'я користувача.");
        }

        if (!IsValidEmail(email))
        {
            return BadRequest(
                "Введіть коректну електронну адресу.");
        }

        var existing =
            await _userManager.FindByEmailAsync(email);

        if (existing is not null &&
            existing.Id != user.Id)
        {
            return BadRequest(
                "Користувач із такою електронною адресою вже існує.");
        }

        user.DisplayName = displayName;

        var emailResult =
            await _userManager.SetEmailAsync(user, email);

        if (!emailResult.Succeeded)
            return BadRequest(JoinErrors(emailResult));

        var userNameResult =
            await _userManager.SetUserNameAsync(user, email);

        if (!userNameResult.Succeeded)
            return BadRequest(JoinErrors(userNameResult));

        return Ok(ToResponse(user));
    }

    private static ProfileResponse ToResponse(
        ApplicationUser user)
    {
        return new ProfileResponse
        {
            UserId = user.Id,
            DisplayName = user.DisplayName,
            Email = user.Email ?? string.Empty
        };
    }

    private static string JoinErrors(
        IdentityResult result)
    {
        return string.Join(
            Environment.NewLine,
            result.Errors.Select(error => error.Description));
    }

    private static bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email) ||
            email.Length > 256 ||
            !email.Contains('@'))
        {
            return false;
        }

        try
        {
            var address = new MailAddress(email);

            return address.Address.Equals(
                       email,
                       StringComparison.OrdinalIgnoreCase) &&
                   address.Host.Contains('.');
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
