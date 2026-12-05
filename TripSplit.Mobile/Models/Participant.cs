using TripSplit.Services;

namespace TripSplit.Models;

public class Participant
{
    public int Id { get; set; }

    public int TripId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? PaymentLink { get; set; }

    public string Initial =>
        UiFormat.Initial(Name);

    public bool HasPaymentLink =>
        !string.IsNullOrWhiteSpace(PaymentLink);
}