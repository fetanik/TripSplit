using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TripSplit.Api.Data;
using TripSplit.Api.DTOs;
using TripSplit.Api.Services;

namespace TripSplit.Api.Controllers;

[Authorize]
[ApiController]
public class InsightsController : ControllerBase
{
    private readonly AppDbContext _context;

    public InsightsController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet("api/trips/{tripId:int}/budget")]
    public async Task<ActionResult<BudgetResponse>> GetBudget(int tripId)
    {
        if (!await OwnsTripAsync(tripId))
            return NotFound();

        var trip = await _context.Trips.FirstAsync(item => item.Id == tripId);
        var spent = await _context.Expenses
            .Where(expense => expense.TripId == tripId)
            .SumAsync(expense => (decimal?)expense.Amount) ?? 0m;
        var snapshot = TripBudgetMath.Calculate(trip.Budget, spent);

        return Ok(new BudgetResponse
        {
            Spent = snapshot.Spent,
            Budget = snapshot.Budget,
            Remaining = snapshot.Remaining,
            UsedPercent = snapshot.UsedPercent,
            HasBudget = snapshot.Budget is not null,
            Warning = snapshot.Warning,
            Overspent = snapshot.Overspent,
            Message = snapshot.Budget is null
                ? "Бюджет не задано."
                : snapshot.Overspent
                    ? "Витрати перевищили бюджет."
                    : snapshot.Warning
                        ? "Використано щонайменше 80% бюджету."
                        : "Бюджет у межах плану."
        });
    }

    [HttpDelete("api/trips/{tripId:int}/budget")]
    public async Task<IActionResult> ClearBudget(int tripId)
    {
        if (!await OwnsTripAsync(tripId))
            return NotFound();

        var trip = await _context.Trips.FirstAsync(item => item.Id == tripId);
        trip.Budget = null;
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("api/trips/{tripId:int}/settlement-comparison")]
    public async Task<ActionResult<SettlementComparisonResponse>> Compare(int tripId)
    {
        var balance = await BuildBalancesAsync(tripId);
        if (balance is null)
            return NotFound();

        return Ok(SettlementOptimizer.Compare(balance));
    }

    [HttpGet("api/trips/{tripId:int}/report.csv")]
    public async Task<IActionResult> Export(int tripId)
    {
        if (!await OwnsTripAsync(tripId))
            return NotFound();

        var trip = await _context.Trips.FirstAsync(item => item.Id == tripId);
        var participants = await _context.Participants
            .Where(item => item.TripId == tripId)
            .ToListAsync();
        var expenses = await _context.Expenses
            .Where(item => item.TripId == tripId)
            .ToListAsync();
        var expenseIds = expenses.Select(item => item.Id).ToList();
        var shares = await _context.ExpenseShares
            .Where(item => expenseIds.Contains(item.ExpenseId))
            .ToListAsync();
        var payments = await _context.SettlementPayments
            .Where(item => item.TripId == tripId)
            .ToListAsync();
        var balances = TripLedger.BuildBalances(
            participants,
            expenses,
            shares,
            payments);
        var transfers = TripLedger.CalculateSettlements(balances);
        var spent = expenses.Sum(item => item.Amount);
        var csv = CsvReport.Build(
            trip,
            TripBudgetMath.Calculate(trip.Budget, spent),
            participants,
            expenses,
            shares,
            balances,
            payments,
            transfers);
        var bytes = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true)
            .GetBytes(csv);

        return File(bytes, "text/csv; charset=utf-8", "tripsplit-report.csv");
    }

    [HttpGet("api/stats")]
    public async Task<ActionResult<StatsResponse>> GetStats(
        [FromQuery] int? tripId,
        [FromQuery] string? category)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var trips = _context.Trips.Where(trip => trip.OwnerUserId == userId);
        if (tripId is not null)
            trips = trips.Where(trip => trip.Id == tripId);

        var tripIds = await trips.Select(trip => trip.Id).ToListAsync();
        if (tripId is not null && tripIds.Count == 0)
            return NotFound();

        var expenses = await _context.Expenses
            .Where(expense => tripIds.Contains(expense.TripId))
            .ToListAsync();
        var filtered = string.IsNullOrWhiteSpace(category)
            ? expenses
            : expenses
                .Where(expense =>
                    string.Equals(
                        expense.Category,
                        ExpenseCategories.Normalize(category),
                        StringComparison.Ordinal))
                .ToList();
        var participants = await _context.Participants
            .Where(item => tripIds.Contains(item.TripId))
            .ToListAsync();
        var shares = await _context.ExpenseShares
            .Where(share => expenses.Select(expense => expense.Id).Contains(share.ExpenseId))
            .ToListAsync();
        var payments = await _context.SettlementPayments
            .Where(payment => tripIds.Contains(payment.TripId))
            .ToListAsync();
        var balances = TripLedger.BuildBalances(
            participants,
            expenses,
            shares,
            payments);
        var budgets = await trips.SumAsync(trip => trip.Budget) ?? 0m;
        var largest = filtered
            .OrderByDescending(expense => expense.Amount)
            .FirstOrDefault();
        var people = participants.Count;

        return Ok(new StatsResponse
        {
            TotalSpent = decimal.Round(
                filtered.Sum(expense => expense.Amount),
                2),
            TotalBudget = decimal.Round(budgets, 2),
            OutstandingDebt = decimal.Round(
                balances.Where(item => item.Balance > 0).Sum(item => item.Balance),
                2),
            Repaid = decimal.Round(payments.Sum(item => item.Amount), 2),
            LargestExpense = largest?.Amount ?? 0m,
            LargestExpenseTitle = largest?.Title ?? string.Empty,
            AveragePerParticipant = people == 0
                ? 0m
                : decimal.Round(
                    filtered.Sum(expense => expense.Amount) / people,
                    2,
                    MidpointRounding.AwayFromZero),
            ByCategory = filtered
                .GroupBy(expense => expense.Category)
                .Select(group => new NamedAmount
                {
                    Name = group.Key,
                    Amount = decimal.Round(group.Sum(expense => expense.Amount), 2)
                })
                .OrderByDescending(item => item.Amount)
                .ToList(),
            ByDay = filtered
                .GroupBy(expense => expense.Date)
                .Select(group => new NamedAmount
                {
                    Name = group.Key.ToString("dd.MM.yyyy"),
                    Amount = decimal.Round(group.Sum(expense => expense.Amount), 2)
                })
                .OrderBy(item => item.Name)
                .ToList()
        });
    }

    private async Task<List<ParticipantBalanceResponse>?> BuildBalancesAsync(int tripId)
    {
        if (!await OwnsTripAsync(tripId))
            return null;

        var participants = await _context.Participants
            .Where(item => item.TripId == tripId)
            .ToListAsync();
        var expenses = await _context.Expenses
            .Where(item => item.TripId == tripId)
            .ToListAsync();
        var ids = expenses.Select(item => item.Id).ToList();
        var shares = await _context.ExpenseShares
            .Where(item => ids.Contains(item.ExpenseId))
            .ToListAsync();
        var payments = await _context.SettlementPayments
            .Where(item => item.TripId == tripId)
            .ToListAsync();

        return TripLedger.BuildBalances(participants, expenses, shares, payments);
    }

    private async Task<bool> OwnsTripAsync(int tripId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return await _context.Trips.AnyAsync(trip =>
            trip.Id == tripId &&
            trip.OwnerUserId == userId);
    }
}
