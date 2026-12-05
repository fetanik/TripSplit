namespace TripSplit.Api.Models;

public class SettlementPayment
{
    public int Id { get; set; }

    public int TripId { get; set; }

    public int FromParticipantId { get; set; }

    public int ToParticipantId { get; set; }

    public decimal Amount { get; set; }

    public DateTimeOffset PaidAt { get; set; }

    public string? Note { get; set; }
}
