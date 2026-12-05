namespace TripSplit.Api.DTOs;

public class CreatePaymentRequest
{
    public int FromParticipantId { get; set; }

    public int ToParticipantId { get; set; }

    public decimal Amount { get; set; }

    public DateTimeOffset PaidAt { get; set; }

    public string? Note { get; set; }
}

public class SettlementPaymentResponse
{
    public int Id { get; set; }

    public int TripId { get; set; }

    public int FromParticipantId { get; set; }

    public string FromParticipantName { get; set; } = string.Empty;

    public int ToParticipantId { get; set; }

    public string ToParticipantName { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public DateTimeOffset PaidAt { get; set; }

    public string? Note { get; set; }
}
