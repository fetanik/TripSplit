using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TripSplit.Api.Data;
using TripSplit.Api.DTOs;
using TripSplit.Api.Services;

namespace TripSplit.Api.Controllers;

[Authorize]
[ApiController]
public class OverviewController : ControllerBase
{
    private readonly AppDbContext _context;

    public OverviewController(AppDbContext context)
    {
        _context = context;
    }

    // GET: api/expenses
    [HttpGet("api/expenses")]
    public async Task<ActionResult<IEnumerable<OwnerExpenseResponse>>>
        GetExpenses()
    {
        var data = await LoadOwnerDataAsync();

        var result = data.Expenses
            .OrderByDescending(expense => expense.Date)
            .ThenByDescending(expense => expense.Id)
            .Select(expense => new OwnerExpenseResponse
            {
                Id = expense.Id,
                TripId = expense.TripId,
                TripName = data.Trips[expense.TripId].Name,
                Title = expense.Title,
                Amount = expense.Amount,
                PaidByName = data.ParticipantNames
                    .GetValueOrDefault(expense.PaidByParticipantId)
                    ?? string.Empty,
                Date = expense.Date,
                Category = ExpenseCategories.Normalize(expense.Category)
            })
            .ToList();

        return Ok(result);
    }

    // GET: api/settlements
    [HttpGet("api/settlements")]
    public async Task<ActionResult<IEnumerable<TripSettlementsResponse>>>
        GetSettlements()
    {
        var data = await LoadOwnerDataAsync();
        var result = new List<TripSettlementsResponse>();

        foreach (var trip in data.Trips.Values
                     .OrderBy(trip => trip.Name))
        {
            var participants = data.Participants
                .Where(participant =>
                    participant.TripId == trip.Id)
                .OrderBy(participant => participant.Name)
                .ToList();

            var expenses = data.Expenses
                .Where(expense => expense.TripId == trip.Id)
                .ToList();

            var expenseIds = expenses
                .Select(expense => expense.Id)
                .ToHashSet();

            var shares = data.Shares
                .Where(share =>
                    expenseIds.Contains(share.ExpenseId))
                .ToList();

            var payments = data.Payments
                .Where(payment => payment.TripId == trip.Id)
                .ToList();

            var balances = TripLedger.BuildBalances(
                participants,
                expenses,
                shares,
                payments);

            var settlements = TripLedger.CalculateSettlements(balances);

            result.Add(new TripSettlementsResponse
            {
                TripId = trip.Id,
                TripName = trip.Name,
                Destination = trip.Destination,
                RemainingAmount = decimal.Round(
                    balances
                        .Where(balance => balance.Balance > 0)
                        .Sum(balance => balance.Balance),
                    2),
                CompletedPaymentCount = payments.Count,
                Settlements = settlements
            });
        }

        return Ok(result);
    }

    private async Task<OwnerData> LoadOwnerDataAsync()
    {
        var userId = GetCurrentUserId();

        var trips = await _context.Trips
            .Where(trip => trip.OwnerUserId == userId)
            .ToListAsync();

        var tripIds = trips
            .Select(trip => trip.Id)
            .ToList();

        var expenses = tripIds.Count == 0
            ? []
            : await _context.Expenses
                .Where(expense =>
                    tripIds.Contains(expense.TripId))
                .ToListAsync();

        var participants = tripIds.Count == 0
            ? []
            : await _context.Participants
                .Where(participant =>
                    tripIds.Contains(participant.TripId))
                .ToListAsync();

        var expenseIds = expenses
            .Select(expense => expense.Id)
            .ToList();

        var shares = expenseIds.Count == 0
            ? []
            : await _context.ExpenseShares
                .Where(share =>
                    expenseIds.Contains(share.ExpenseId))
                .ToListAsync();

        var payments = tripIds.Count == 0
            ? []
            : await _context.SettlementPayments
                .Where(payment => tripIds.Contains(payment.TripId))
                .ToListAsync();

        return new OwnerData(
            trips.ToDictionary(trip => trip.Id),
            expenses,
            participants,
            participants.ToDictionary(
                participant => participant.Id,
                participant => participant.Name),
            shares,
            payments);
    }

    private string GetCurrentUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException(
                "User identifier was not found.");
    }

    private sealed record OwnerData(
        Dictionary<int, Models.Trip> Trips,
        List<Models.Expense> Expenses,
        List<Models.Participant> Participants,
        Dictionary<int, string> ParticipantNames,
        List<Models.ExpenseShare> Shares,
        List<Models.SettlementPayment> Payments);
}
