using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TripSplit.Api.Data;
using TripSplit.Api.DTOs;
using TripSplit.Api.Models;

namespace TripSplit.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/trips/{tripId:int}/checklist")]
public class ChecklistController : ControllerBase
{
    private static readonly string[] Categories =
    [
        "Документи",
        "Бронювання",
        "Транспорт",
        "Речі",
        "Інше"
    ];

    private readonly AppDbContext _context;

    public ChecklistController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ChecklistItem>>> Get(int tripId)
    {
        if (!await OwnsTripAsync(tripId))
            return NotFound();

        var items = await _context.ChecklistItems
            .Where(item => item.TripId == tripId)
            .OrderBy(item => item.SortOrder)
            .ThenBy(item => item.Id)
            .ToListAsync();

        return Ok(items);
    }

    [HttpPost]
    public async Task<ActionResult<ChecklistItem>> Create(
        int tripId,
        ChecklistRequest request)
    {
        if (!await OwnsTripAsync(tripId))
            return NotFound();

        var item = new ChecklistItem { TripId = tripId };
        var error = Apply(item, request);
        if (error is not null)
            return BadRequest(error);

        item.SortOrder = await _context.ChecklistItems
            .Where(existing => existing.TripId == tripId)
            .Select(existing => (int?)existing.SortOrder)
            .MaxAsync() ?? 0;
        item.SortOrder++;

        _context.ChecklistItems.Add(item);
        await _context.SaveChangesAsync();
        return Ok(item);
    }

    [HttpPost("template")]
    public async Task<ActionResult<IEnumerable<ChecklistItem>>> AddTemplate(int tripId)
    {
        if (!await OwnsTripAsync(tripId))
            return NotFound();

        var order = await _context.ChecklistItems
            .Where(item => item.TripId == tripId)
            .Select(item => (int?)item.SortOrder)
            .MaxAsync() ?? 0;

        var templates = new (string Title, string Category)[]
        {
            ("Перевірити документи", "Документи"),
            ("Підтвердити бронювання житла", "Бронювання"),
            ("Квитки та трансфер", "Транспорт"),
            ("Зібрати речі", "Речі"),
            ("Дрібниці перед виїздом", "Інше")
        };

        var created = new List<ChecklistItem>();
        foreach (var template in templates)
        {
            order++;
            var item = new ChecklistItem
            {
                TripId = tripId,
                Title = template.Title,
                Category = template.Category,
                SortOrder = order
            };
            created.Add(item);
        }

        _context.ChecklistItems.AddRange(created);
        await _context.SaveChangesAsync();
        return Ok(created);
    }

    [HttpPut("{itemId:int}")]
    public async Task<ActionResult<ChecklistItem>> Update(
        int tripId,
        int itemId,
        ChecklistRequest request)
    {
        if (!await OwnsTripAsync(tripId))
            return NotFound();

        var item = await _context.ChecklistItems
            .FirstOrDefaultAsync(existing =>
                existing.Id == itemId &&
                existing.TripId == tripId);

        if (item is null)
            return NotFound();

        var error = Apply(item, request);
        if (error is not null)
            return BadRequest(error);

        await _context.SaveChangesAsync();
        return Ok(item);
    }

    [HttpDelete("{itemId:int}")]
    public async Task<IActionResult> Delete(int tripId, int itemId)
    {
        if (!await OwnsTripAsync(tripId))
            return NotFound();

        var item = await _context.ChecklistItems
            .FirstOrDefaultAsync(existing =>
                existing.Id == itemId &&
                existing.TripId == tripId);

        if (item is null)
            return NotFound();

        _context.ChecklistItems.Remove(item);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    private static string? Apply(ChecklistItem item, ChecklistRequest request)
    {
        var title = request.Title?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(title))
            return "Назва пункту є обов'язковою.";

        var category = Categories.FirstOrDefault(value =>
            string.Equals(value, request.Category?.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? "Інше";

        item.Title = title;
        item.Category = category;
        item.IsCompleted = request.IsCompleted;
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
