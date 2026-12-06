using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TripSplit.Api.Data;
using TripSplit.Api.DTOs;
using TripSplit.Api.Models;
using TripSplit.Api.Services;

namespace TripSplit.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/trips/{tripId:int}/activities")]
public class ActivitiesController : ControllerBase
{
    private readonly AppDbContext _context;

    public ActivitiesController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<TripActivity>>> Get(int tripId)
    {
        if (!await OwnsTripAsync(tripId))
            return NotFound();

        var items = await _context.TripActivities
            .Where(activity => activity.TripId == tripId)
            .OrderBy(activity => activity.Date)
            .ThenBy(activity => activity.Time)
            .ThenBy(activity => activity.Id)
            .ToListAsync();

        return Ok(items);
    }

    [HttpPost]
    public async Task<ActionResult<TripActivity>> Create(
        int tripId,
        ActivityRequest request)
    {
        if (!await OwnsTripAsync(tripId))
            return NotFound();

        var trip = await _context.Trips.FirstAsync(item => item.Id == tripId);
        var activity = new TripActivity { TripId = tripId };
        var error = Apply(activity, request, trip);
        if (error is not null)
            return BadRequest(error);

        _context.TripActivities.Add(activity);
        await _context.SaveChangesAsync();
        return Ok(activity);
    }

    [HttpPut("{activityId:int}")]
    public async Task<ActionResult<TripActivity>> Update(
        int tripId,
        int activityId,
        ActivityRequest request)
    {
        if (!await OwnsTripAsync(tripId))
            return NotFound();

        var activity = await _context.TripActivities
            .FirstOrDefaultAsync(item =>
                item.Id == activityId &&
                item.TripId == tripId);

        if (activity is null)
            return NotFound();

        var trip = await _context.Trips.FirstAsync(item => item.Id == tripId);
        var error = Apply(activity, request, trip);
        if (error is not null)
            return BadRequest(error);

        await _context.SaveChangesAsync();
        return Ok(activity);
    }

    [HttpDelete("{activityId:int}")]
    public async Task<IActionResult> Delete(int tripId, int activityId)
    {
        if (!await OwnsTripAsync(tripId))
            return NotFound();

        var activity = await _context.TripActivities
            .FirstOrDefaultAsync(item =>
                item.Id == activityId &&
                item.TripId == tripId);

        if (activity is null)
            return NotFound();

        _context.TripActivities.Remove(activity);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    private static string? Apply(
        TripActivity activity,
        ActivityRequest request,
        Trip trip)
    {
        var title = request.Title?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(title))
            return "Назва активності є обов'язковою.";

        if (request.Date < trip.StartDate || request.Date > trip.EndDate)
        {
            return
                "Дата активності має належати до періоду подорожі " +
                $"{trip.StartDate:dd.MM.yyyy}–{trip.EndDate:dd.MM.yyyy}.";
        }

        if (request.EstimatedCost is < 0)
            return "Орієнтовна вартість не може бути від'ємною.";

        activity.Date = request.Date;
        activity.Time = request.Time;
        activity.Title = title;
        activity.Place = request.Place?.Trim() ?? string.Empty;
        activity.Category = ExpenseCategories.Normalize(request.Category);
        activity.Notes = request.Notes?.Trim() ?? string.Empty;
        activity.EstimatedCost = request.EstimatedCost is null
            ? null
            : decimal.Round(
                request.EstimatedCost.Value,
                2,
                MidpointRounding.AwayFromZero);
        activity.IsCompleted = request.IsCompleted;
        return null;
    }

    private async Task<bool> OwnsTripAsync(int tripId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return await _context.Trips.AnyAsync(trip =>
            trip.Id == tripId &&
            trip.OwnerUserId == userId);
    }
}
