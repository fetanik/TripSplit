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
[Route("api/trips/{tripId:int}/payments")]
public class PaymentsController : ControllerBase
{
    private readonly AppDbContext _context;

    public PaymentsController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<SettlementPaymentResponse>>>
        GetPayments(int tripId)
    {
        if (!await OwnsTripAsync(tripId))
            return NotFound();

        var payments = await LoadPaymentsAsync(tripId);
        var names = await ParticipantNamesAsync(tripId);

        return Ok(payments
            .OrderByDescending(payment => payment.PaidAt)
            .ThenByDescending(payment => payment.Id)
            .Select(payment => ToResponse(payment, names))
            .ToList());
    }

    [HttpPost]
    public async Task<ActionResult<SettlementPaymentResponse>> CreatePayment(
        int tripId,
        CreatePaymentRequest request)
    {
        if (!await OwnsTripAsync(tripId))
            return NotFound();

        var amount = decimal.Round(
            request.Amount,
            2,
            MidpointRounding.AwayFromZero);

        if (amount <= 0)
            return BadRequest("Сума переказу повинна бути більшою за нуль.");

        if (request.FromParticipantId == request.ToParticipantId)
        {
            return BadRequest(
                "Відправник і отримувач мають бути різними учасниками.");
        }

        var participants = await _context.Participants
            .Where(participant => participant.TripId == tripId)
            .ToListAsync();

        var from = participants.FirstOrDefault(
            participant => participant.Id == request.FromParticipantId);
        var to = participants.FirstOrDefault(
            participant => participant.Id == request.ToParticipantId);

        if (from is null || to is null)
        {
            return BadRequest(
                "Обидва учасники мають належати цій подорожі.");
        }

        var balances = await BuildBalancesAsync(tripId, participants);
        var fromBalance = balances.First(
            balance => balance.ParticipantId == from.Id);
        var toBalance = balances.First(
            balance => balance.ParticipantId == to.Id);

        if (fromBalance.Balance >= 0 || toBalance.Balance <= 0)
        {
            return BadRequest(
                "Переказ можливий лише від того, хто має сплатити, до того, хто має отримати.");
        }

        var maximum = decimal.Round(
            Math.Min(Math.Abs(fromBalance.Balance), toBalance.Balance),
            2);

        if (amount > maximum)
        {
            return BadRequest(
                "Сума більша за залишок цього розрахунку.");
        }

        var note = request.Note?.Trim();

        if (note is { Length: > 500 })
            return BadRequest("Примітка занадто довга.");

        var payment = new SettlementPayment
        {
            TripId = tripId,
            FromParticipantId = from.Id,
            ToParticipantId = to.Id,
            Amount = amount,
            PaidAt = request.PaidAt == default
                ? DateTimeOffset.UtcNow
                : request.PaidAt,
            Note = string.IsNullOrWhiteSpace(note) ? null : note
        };

        _context.SettlementPayments.Add(payment);
        await _context.SaveChangesAsync();

        var names = participants.ToDictionary(
            participant => participant.Id,
            participant => participant.Name);

        return Created(
            $"api/trips/{tripId}/payments/{payment.Id}",
            ToResponse(payment, names));
    }

    [HttpDelete("{paymentId:int}")]
    public async Task<IActionResult> DeletePayment(
        int tripId,
        int paymentId)
    {
        if (!await OwnsTripAsync(tripId))
            return NotFound();

        var payment = await _context.SettlementPayments
            .FirstOrDefaultAsync(item =>
                item.Id == paymentId &&
                item.TripId == tripId);

        if (payment is null)
            return NotFound();

        _context.SettlementPayments.Remove(payment);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    private async Task<List<ParticipantBalanceResponse>> BuildBalancesAsync(
        int tripId,
        List<Participant> participants)
    {
        var expenses = await _context.Expenses
            .Where(expense => expense.TripId == tripId)
            .ToListAsync();

        var expenseIds = expenses.Select(expense => expense.Id).ToList();

        var shares = expenseIds.Count == 0
            ? new List<ExpenseShare>()
            : await _context.ExpenseShares
                .Where(share => expenseIds.Contains(share.ExpenseId))
                .ToListAsync();

        var payments = await LoadPaymentsAsync(tripId);

        return TripLedger.BuildBalances(
            participants,
            expenses,
            shares,
            payments);
    }

    private Task<List<SettlementPayment>> LoadPaymentsAsync(int tripId)
    {
        return _context.SettlementPayments
            .Where(payment => payment.TripId == tripId)
            .ToListAsync();
    }

    private Task<Dictionary<int, string>> ParticipantNamesAsync(int tripId)
    {
        return _context.Participants
            .Where(participant => participant.TripId == tripId)
            .ToDictionaryAsync(
                participant => participant.Id,
                participant => participant.Name);
    }

    private static SettlementPaymentResponse ToResponse(
        SettlementPayment payment,
        IReadOnlyDictionary<int, string> names)
    {
        return new SettlementPaymentResponse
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
        };
    }

    private async Task<bool> OwnsTripAsync(int tripId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        return await _context.Trips.AnyAsync(trip =>
            trip.Id == tripId &&
            trip.OwnerUserId == userId);
    }
}
