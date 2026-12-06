using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TripSplit.Api.Data;
using TripSplit.Api.Models;
using TripSplit.Api.Services;

namespace TripSplit.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class TripsController : ControllerBase
{
    private const long MaxCoverBytes = 5 * 1024 * 1024;

    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _environment;

    public TripsController(
        AppDbContext context,
        IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
    }

    // GET: api/trips
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Trip>>>
        GetTrips()
    {
        var userId =
            GetCurrentUserId();

        var trips =
            await _context.Trips
                .Where(
                    trip =>
                        trip.OwnerUserId ==
                        userId)
                .OrderBy(
                    trip =>
                        trip.StartDate)
                .ToListAsync();

        return Ok(trips);
    }

    // GET: api/trips/2
    [HttpGet("{id:int}")]
    public async Task<ActionResult<Trip>>
        GetTrip(int id)
    {
        var userId =
            GetCurrentUserId();

        var trip =
            await _context.Trips
                .FirstOrDefaultAsync(
                    trip =>
                        trip.Id == id &&
                        trip.OwnerUserId ==
                        userId);

        if (trip is null)
            return NotFound();

        return Ok(trip);
    }

    // POST: api/trips
    [HttpPost]
    public async Task<ActionResult<Trip>>
        CreateTrip(Trip trip)
    {
        var userId =
            GetCurrentUserId();

        trip.Id = 0;

        trip.OwnerUserId =
            userId;

        trip.CoverImagePath = null;

        trip.Name =
            trip.Name?.Trim()
            ?? string.Empty;

        trip.Destination =
            trip.Destination?.Trim()
            ?? string.Empty;

        if (string.IsNullOrWhiteSpace(
                trip.Name))
        {
            return BadRequest(
                "Назва подорожі є обов'язковою.");
        }

        if (string.IsNullOrWhiteSpace(
                trip.Destination))
        {
            return BadRequest(
                "Місце призначення є обов'язковим.");
        }

        if (trip.EndDate <
            trip.StartDate)
        {
            return BadRequest(
                "Дата завершення не може бути раніше дати початку.");
        }

        if (!TryNormalizeBudget(trip.Budget, out var budget, out var budgetError))
            return BadRequest(budgetError);

        trip.Budget = budget;

        _context.Trips.Add(trip);

        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetTrip),
            new
            {
                id = trip.Id
            },
            trip);
    }

    // PUT: api/trips/2
    [HttpPut("{id:int}")]
    public async Task<IActionResult>
        UpdateTrip(
            int id,
            Trip trip)
    {
        var userId =
            GetCurrentUserId();

        var existingTrip =
            await _context.Trips
                .FirstOrDefaultAsync(
                    existing =>
                        existing.Id == id &&
                        existing.OwnerUserId ==
                        userId);

        if (existingTrip is null)
            return NotFound();

        var name =
            trip.Name?.Trim()
            ?? string.Empty;

        var destination =
            trip.Destination?.Trim()
            ?? string.Empty;

        if (string.IsNullOrWhiteSpace(name))
        {
            return BadRequest(
                "Назва подорожі є обов'язковою.");
        }

        if (string.IsNullOrWhiteSpace(
                destination))
        {
            return BadRequest(
                "Місце призначення є обов'язковим.");
        }

        if (trip.EndDate <
            trip.StartDate)
        {
            return BadRequest(
                "Дата завершення не може бути раніше дати початку.");
        }

        if (!TryNormalizeBudget(trip.Budget, out var budget, out var budgetError))
            return BadRequest(budgetError);

        var outside = await _context.TripActivities
            .Where(activity =>
                activity.TripId == id &&
                (activity.Date < trip.StartDate ||
                 activity.Date > trip.EndDate))
            .Select(activity => activity.Title)
            .ToListAsync();

        if (outside.Count > 0)
        {
            return BadRequest(
                "Неможливо змінити дати подорожі: активності «" +
                string.Join("», «", outside) +
                "» опиняться поза її межами.");
        }

        existingTrip.Name =
            name;

        existingTrip.Destination =
            destination;

        existingTrip.StartDate =
            trip.StartDate;

        existingTrip.EndDate =
            trip.EndDate;

        existingTrip.Budget = budget;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    // DELETE: api/trips/2
    [HttpDelete("{id:int}")]
    public async Task<IActionResult>
        DeleteTrip(int id)
    {
        var userId =
            GetCurrentUserId();

        var trip =
            await _context.Trips
                .FirstOrDefaultAsync(
                    trip =>
                        trip.Id == id &&
                        trip.OwnerUserId ==
                        userId);

        if (trip is null)
            return NotFound();

        var coverPath = trip.CoverImagePath;

        var payments = await _context.SettlementPayments
            .Where(payment => payment.TripId == id)
            .ToListAsync();

        _context.SettlementPayments.RemoveRange(payments);
        _context.Trips.Remove(trip);

        await _context.SaveChangesAsync();
        TryDeleteStoredCover(coverPath);

        return NoContent();
    }

    // POST: api/trips/2/cover
    [HttpPost("{id:int}/cover")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 6 * 1024 * 1024)]
    public async Task<ActionResult<Trip>> UploadCover(
        int id,
        [FromForm] IFormFile? file)
    {
        var trip = await FindOwnedTripAsync(id);

        if (trip is null)
            return NotFound();

        if (file is null || file.Length == 0)
        {
            return BadRequest(
                "Оберіть зображення обкладинки.");
        }

        if (file.Length > MaxCoverBytes)
        {
            return BadRequest(
                "Зображення має бути не більше 5 МБ.");
        }

        byte[] bytes;

        await using (var stream = file.OpenReadStream())
        {
            using var buffer = new MemoryStream();
            await stream.CopyToAsync(buffer);
            bytes = buffer.ToArray();
        }

        if (bytes.Length == 0 || bytes.Length > MaxCoverBytes)
        {
            return BadRequest(
                "Зображення має бути не більше 5 МБ.");
        }

        var extension = DetectImageExtension(bytes);

        if (extension is null ||
            !ContentTypeMatches(file.ContentType, extension))
        {
            return BadRequest(
                "Дозволені лише зображення JPEG, PNG або WebP.");
        }

        var uploads = GetUploadsDirectory();
        var fileName = Guid.NewGuid().ToString("N") + extension;
        var fullPath = Path.Combine(uploads, fileName);
        var previousPath = trip.CoverImagePath;

        await System.IO.File.WriteAllBytesAsync(
            fullPath,
            bytes);

        trip.CoverImagePath = "/uploads/trips/" + fileName;
        await _context.SaveChangesAsync();
        TryDeleteStoredCover(previousPath);

        return Ok(trip);
    }

    // DELETE: api/trips/2/cover
    [HttpDelete("{id:int}/cover")]
    public async Task<ActionResult<Trip>> DeleteCover(int id)
    {
        var trip = await FindOwnedTripAsync(id);

        if (trip is null)
            return NotFound();

        var previousPath = trip.CoverImagePath;
        trip.CoverImagePath = null;
        await _context.SaveChangesAsync();
        TryDeleteStoredCover(previousPath);

        return Ok(trip);
    }

    private async Task<Trip?> FindOwnedTripAsync(int id)
    {
        var userId = GetCurrentUserId();

        return await _context.Trips
            .FirstOrDefaultAsync(trip =>
                trip.Id == id &&
                trip.OwnerUserId == userId);
    }

    private string GetUploadsDirectory()
    {
        var webRoot = _environment.WebRootPath;

        if (string.IsNullOrWhiteSpace(webRoot))
        {
            webRoot = Path.Combine(
                _environment.ContentRootPath,
                "wwwroot");
        }

        var uploads = Path.Combine(
            webRoot,
            "uploads",
            "trips");

        Directory.CreateDirectory(uploads);

        return uploads;
    }

    private void TryDeleteStoredCover(string? relativePath)
    {
        var fileName = SafeCoverFileName(relativePath);

        if (fileName is null)
            return;

        var fullPath = Path.GetFullPath(
            Path.Combine(GetUploadsDirectory(), fileName));
        var root = Path.GetFullPath(GetUploadsDirectory());

        if (!fullPath.StartsWith(
                root + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (System.IO.File.Exists(fullPath))
            System.IO.File.Delete(fullPath);
    }

    private static string? SafeCoverFileName(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
            return null;

        var normalized = relativePath
            .Replace('\\', '/')
            .Trim();

        const string prefix = "/uploads/trips/";

        if (!normalized.StartsWith(
                prefix,
                StringComparison.Ordinal) ||
            normalized.Contains("..", StringComparison.Ordinal))
        {
            return null;
        }

        var fileName = Path.GetFileName(normalized);

        if (string.IsNullOrWhiteSpace(fileName) ||
            fileName != normalized[prefix.Length..])
        {
            return null;
        }

        return fileName;
    }

    private static string? DetectImageExtension(byte[] bytes)
    {
        if (bytes.Length >= 3 &&
            bytes[0] == 0xFF &&
            bytes[1] == 0xD8 &&
            bytes[2] == 0xFF)
        {
            return ".jpg";
        }

        if (bytes.Length >= 8 &&
            bytes[0] == 0x89 &&
            bytes[1] == 0x50 &&
            bytes[2] == 0x4E &&
            bytes[3] == 0x47)
        {
            return ".png";
        }

        if (bytes.Length >= 12 &&
            bytes[0] == 0x52 &&
            bytes[1] == 0x49 &&
            bytes[2] == 0x46 &&
            bytes[3] == 0x46 &&
            bytes[8] == 0x57 &&
            bytes[9] == 0x45 &&
            bytes[10] == 0x42 &&
            bytes[11] == 0x50)
        {
            return ".webp";
        }

        return null;
    }

    private static bool ContentTypeMatches(
        string? contentType,
        string extension)
    {
        if (string.IsNullOrWhiteSpace(contentType) ||
            contentType.Equals(
                "application/octet-stream",
                StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return extension switch
        {
            ".jpg" =>
                contentType.Equals(
                    "image/jpeg",
                    StringComparison.OrdinalIgnoreCase) ||
                contentType.Equals(
                    "image/jpg",
                    StringComparison.OrdinalIgnoreCase),
            ".png" =>
                contentType.Equals(
                    "image/png",
                    StringComparison.OrdinalIgnoreCase),
            ".webp" =>
                contentType.Equals(
                    "image/webp",
                    StringComparison.OrdinalIgnoreCase),
            _ => false
        };
    }

    private static bool TryNormalizeBudget(
        decimal? value,
        out decimal? budget,
        out string? error)
    {
        if (value is null)
        {
            budget = null;
            error = null;
            return true;
        }

        budget = decimal.Round(
            value.Value,
            2,
            MidpointRounding.AwayFromZero);

        if (budget < 0)
        {
            error = "Бюджет не може бути від'ємним.";
            return false;
        }

        error = null;
        return true;
    }

    private string GetCurrentUserId()
    {
        return User.FindFirstValue(
                   ClaimTypes.NameIdentifier)
               ?? throw new InvalidOperationException(
                   "User identifier was not found.");
    }
}