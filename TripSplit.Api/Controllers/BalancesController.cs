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
[Route("api/trips/{tripId:int}/balances")]
public class BalancesController : ControllerBase
{
    private readonly AppDbContext _context;

    public BalancesController(AppDbContext context)
    {
        _context = context;
    }

    // GET: api/trips/2/balances
    [HttpGet]
    public async Task<ActionResult<BalanceResponse>> GetBalances(
        int tripId)
    {
        if (!await OwnsTripAsync(tripId))
            return NotFound();

        var participants = await _context.Participants
            .Where(participant => participant.TripId == tripId)
            .OrderBy(participant => participant.Name)
            .ToListAsync();

        var expenses = await _context.Expenses
            .Where(expense => expense.TripId == tripId)
            .ToListAsync();

        var expenseIds = expenses
            .Select(expense => expense.Id)
            .ToList();

        var shares = expenseIds.Count == 0
            ? new List<Models.ExpenseShare>()
            : await _context.ExpenseShares
                .Where(share =>
                    expenseIds.Contains(share.ExpenseId))
                .ToListAsync();

        var payments = await _context.SettlementPayments
            .Where(payment => payment.TripId == tripId)
            .ToListAsync();

        var balances = TripLedger.BuildBalances(
            participants,
            expenses,
            shares,
            payments);

        var names = participants.ToDictionary(
            participant => participant.Id,
            participant => participant.Name);

        var links = participants.ToDictionary(
            participant => participant.Id,
            participant => participant.PaymentLink);

        var settlements = TripLedger.CalculateSettlements(balances);

        foreach (var settlement in settlements)
        {
            settlement.ToPaymentLink =
                links.GetValueOrDefault(settlement.ToParticipantId);
        }

        return Ok(
            new BalanceResponse
            {
                TotalExpenses =
                    decimal.Round(
                        expenses.Sum(
                            expense => expense.Amount),
                        2),

                Balances = balances,

                Settlements = settlements,

                Payments = payments
                    .OrderByDescending(payment => payment.PaidAt)
                    .ThenByDescending(payment => payment.Id)
                    .Select(payment => new SettlementPaymentResponse
                    {
                        Id = payment.Id,
                        TripId = payment.TripId,
                        FromParticipantId = payment.FromParticipantId,
                        FromParticipantName = names.GetValueOrDefault(
                            payment.FromParticipantId) ?? string.Empty,
                        ToParticipantId = payment.ToParticipantId,
                        ToParticipantName = names.GetValueOrDefault(
                            payment.ToParticipantId) ?? string.Empty,
                        Amount = payment.Amount,
                        PaidAt = payment.PaidAt,
                        Note = payment.Note
                    })
                    .ToList()
            });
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