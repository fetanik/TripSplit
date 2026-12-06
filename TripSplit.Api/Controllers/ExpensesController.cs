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
[Route("api/trips/{tripId:int}/expenses")]
public class ExpensesController : ControllerBase
{
    private readonly AppDbContext _context;

    public ExpensesController(AppDbContext context)
    {
        _context = context;
    }

    // GET: api/trips/2/expenses
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ExpenseResponse>>> GetExpenses(
        int tripId)
    {
        if (!await OwnsTripAsync(tripId))
            return NotFound();

        var expenses = await _context.Expenses
            .Where(expense => expense.TripId == tripId)
            .OrderByDescending(expense => expense.Date)
            .ThenByDescending(expense => expense.Id)
            .ToListAsync();

        var participants = await _context.Participants
            .Where(participant => participant.TripId == tripId)
            .ToDictionaryAsync(
                participant => participant.Id,
                participant => participant.Name);

        var expenseIds = expenses
            .Select(expense => expense.Id)
            .ToList();

        var shares = expenseIds.Count == 0
            ? new List<ExpenseShare>()
            : await _context.ExpenseShares
                .Where(share =>
                    expenseIds.Contains(share.ExpenseId))
                .ToListAsync();

        var result = expenses
            .Select(expense =>
                ToResponse(
                    expense,
                    shares.Where(
                        share =>
                            share.ExpenseId == expense.Id),
                    participants))
            .ToList();

        return Ok(result);
    }

    // GET: api/trips/2/expenses/1
    [HttpGet("{expenseId:int}")]
    public async Task<ActionResult<ExpenseResponse>> GetExpense(
        int tripId,
        int expenseId)
    {
        if (!await OwnsTripAsync(tripId))
            return NotFound();

        var expense = await _context.Expenses
            .FirstOrDefaultAsync(
                expense =>
                    expense.Id == expenseId &&
                    expense.TripId == tripId);

        if (expense is null)
            return NotFound("Витрату не знайдено.");

        var shares = await _context.ExpenseShares
            .Where(share =>
                share.ExpenseId == expenseId)
            .ToListAsync();

        var participants = await _context.Participants
            .Where(participant =>
                participant.TripId == tripId)
            .ToDictionaryAsync(
                participant => participant.Id,
                participant => participant.Name);

        return Ok(
            ToResponse(
                expense,
                shares,
                participants));
    }

    // POST: api/trips/2/expenses
    [HttpPost]
    public async Task<ActionResult<ExpenseResponse>> CreateExpense(
        int tripId,
        CreateExpenseRequest request)
    {
        if (!await OwnsTripAsync(tripId))
            return NotFound();

        var title =
            request.Title?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(title))
            return BadRequest(
                "Назва витрати є обов'язковою.");

        var amount = decimal.Round(
            request.Amount,
            2,
            MidpointRounding.AwayFromZero);

        if (amount <= 0)
            return BadRequest(
                "Сума витрати повинна бути більшою за нуль.");

        var tripParticipants =
            await _context.Participants
                .Where(participant =>
                    participant.TripId == tripId)
                .ToListAsync();

        var payer = tripParticipants
            .FirstOrDefault(
                participant =>
                    participant.Id ==
                    request.PaidByParticipantId);

        if (payer is null)
        {
            return BadRequest(
                "Платник не належить до цієї подорожі.");
        }

        var validParticipantIds =
            tripParticipants
                .Select(participant => participant.Id)
                .ToHashSet();

        var built = BuildShares(
            request,
            amount,
            validParticipantIds);

        if (built.Error is not null)
            return BadRequest(built.Error);

        await using var transaction =
            await _context.Database
                .BeginTransactionAsync();

        var expense = new Expense
        {
            TripId = tripId,
            Title = title,
            Amount = amount,
            PaidByParticipantId =
                request.PaidByParticipantId,
            Date = request.Date,
            Note =
                request.Note?.Trim() ??
                string.Empty,
            Category = ExpenseCategories.Normalize(request.Category),
            SplitMode = built.Mode
        };

        _context.Expenses.Add(expense);

        await _context.SaveChangesAsync();

        foreach (var share in built.Shares)
            share.ExpenseId = expense.Id;

        _context.ExpenseShares
            .AddRange(built.Shares);

        await _context.SaveChangesAsync();

        await transaction.CommitAsync();

        var participantNames =
            tripParticipants
                .ToDictionary(
                    participant => participant.Id,
                    participant => participant.Name);

        var result =
            ToResponse(
                expense,
                built.Shares,
                participantNames);

        return CreatedAtAction(
            nameof(GetExpense),
            new
            {
                tripId,
                expenseId = expense.Id
            },
            result);
    }

    // PUT: api/trips/2/expenses/1
    [HttpPut("{expenseId:int}")]
    public async Task<ActionResult<ExpenseResponse>> UpdateExpense(
        int tripId,
        int expenseId,
        CreateExpenseRequest request)
    {
        if (!await OwnsTripAsync(tripId))
            return NotFound();

        var expense = await _context.Expenses
            .FirstOrDefaultAsync(
                expense =>
                    expense.Id == expenseId &&
                    expense.TripId == tripId);

        if (expense is null)
            return NotFound("Витрату не знайдено.");

        var title =
            request.Title?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(title))
            return BadRequest(
                "Назва витрати є обов'язковою.");

        var amount = decimal.Round(
            request.Amount,
            2,
            MidpointRounding.AwayFromZero);

        if (amount <= 0)
            return BadRequest(
                "Сума витрати повинна бути більшою за нуль.");

        var tripParticipants =
            await _context.Participants
                .Where(participant =>
                    participant.TripId == tripId)
                .ToListAsync();

        var payer = tripParticipants
            .FirstOrDefault(
                participant =>
                    participant.Id ==
                    request.PaidByParticipantId);

        if (payer is null)
        {
            return BadRequest(
                "Платник не належить до цієї подорожі.");
        }

        var validParticipantIds =
            tripParticipants
                .Select(participant => participant.Id)
                .ToHashSet();

        var built = BuildShares(
            request,
            amount,
            validParticipantIds);

        if (built.Error is not null)
            return BadRequest(built.Error);

        await using var transaction =
            await _context.Database
                .BeginTransactionAsync();

        expense.Title = title;
        expense.Amount = amount;
        expense.PaidByParticipantId =
            request.PaidByParticipantId;
        expense.Date = request.Date;
        expense.Note =
            request.Note?.Trim() ??
            string.Empty;
        expense.Category = ExpenseCategories.Normalize(request.Category);
        expense.SplitMode = built.Mode;

        var oldShares =
            await _context.ExpenseShares
                .Where(share =>
                    share.ExpenseId == expenseId)
                .ToListAsync();

        _context.ExpenseShares
            .RemoveRange(oldShares);

        await _context.SaveChangesAsync();

        foreach (var share in built.Shares)
            share.ExpenseId = expense.Id;

        _context.ExpenseShares
            .AddRange(built.Shares);

        await _context.SaveChangesAsync();

        await transaction.CommitAsync();

        var participantNames =
            tripParticipants
                .ToDictionary(
                    participant => participant.Id,
                    participant => participant.Name);

        return Ok(
            ToResponse(
                expense,
                built.Shares,
                participantNames));
    }

    // DELETE: api/trips/2/expenses/1
    [HttpDelete("{expenseId:int}")]
    public async Task<IActionResult> DeleteExpense(
        int tripId,
        int expenseId)
    {
        if (!await OwnsTripAsync(tripId))
            return NotFound();

        var expense = await _context.Expenses
            .FirstOrDefaultAsync(
                expense =>
                    expense.Id == expenseId &&
                    expense.TripId == tripId);

        if (expense is null)
            return NotFound();

        _context.Expenses.Remove(expense);

        await _context.SaveChangesAsync();

        return NoContent();
    }

    private static ExpenseResponse ToResponse(
        Expense expense,
        IEnumerable<ExpenseShare> shares,
        Dictionary<int, string> participantNames)
    {
        return new ExpenseResponse
        {
            Id = expense.Id,
            TripId = expense.TripId,
            Title = expense.Title,
            Amount = expense.Amount,

            PaidByParticipantId =
                expense.PaidByParticipantId,

            PaidByName =
                participantNames.GetValueOrDefault(
                    expense.PaidByParticipantId,
                    "Невідомий учасник"),

            Date = expense.Date,
            Note = expense.Note,
            Category = ExpenseCategories.Normalize(expense.Category),
            SplitMode = string.IsNullOrWhiteSpace(expense.SplitMode)
                ? ExpenseSplit.Equal
                : expense.SplitMode,

            Shares = shares
                .Select(
                    share =>
                        new ExpenseShareResponse
                        {
                            ParticipantId =
                                share.ParticipantId,

                            ParticipantName =
                                participantNames
                                    .GetValueOrDefault(
                                        share.ParticipantId,
                                        "Невідомий учасник"),

                            ShareAmount =
                                share.ShareAmount,
                            SharePercent =
                                share.SharePercent
                        })
                .ToList()
        };
    }

    private static (string? Error, string Mode, List<ExpenseShare> Shares) BuildShares(
        CreateExpenseRequest request,
        decimal amount,
        HashSet<int> validParticipantIds)
    {
        var inputs = (request.Shares ?? [])
            .Select(share => new ExpenseSplit.ShareInput(
                share.ParticipantId,
                share.Amount,
                share.Percent))
            .ToList();

        if (!ExpenseSplit.TryBuild(
                amount,
                request.SplitMode,
                request.ParticipantIds,
                inputs,
                out var mode,
                out var drafts,
                out var error))
        {
            return (error, mode, []);
        }

        if (drafts.Any(draft =>
                !validParticipantIds.Contains(draft.ParticipantId)))
        {
            return (
                "Один або кілька учасників не належать до цієї подорожі.",
                mode,
                []);
        }

        return (
            null,
            mode,
            drafts.Select(draft => new ExpenseShare
            {
                ParticipantId = draft.ParticipantId,
                ShareAmount = draft.Amount,
                SharePercent = draft.Percent
            }).ToList());
    }

    private static List<decimal> SplitAmount(
        decimal amount,
        int participantCount)
    {
        return ExpenseSplit.SplitEqual(amount, participantCount);
    }

    private async Task<bool> OwnsTripAsync(int tripId)
    {
        var userId = GetCurrentUserId();

        return await _context.Trips.AnyAsync(
            trip =>
                trip.Id == tripId &&
                trip.OwnerUserId == userId);
    }

    private string GetCurrentUserId()
    {
        return User.FindFirstValue(
                   ClaimTypes.NameIdentifier)
               ?? throw new InvalidOperationException(
                   "User identifier was not found.");
    }
}