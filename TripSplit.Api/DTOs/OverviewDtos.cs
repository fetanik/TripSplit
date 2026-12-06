namespace TripSplit.Api.DTOs;

public class OwnerExpenseResponse
{
    public int Id { get; set; }

    public int TripId { get; set; }

    public string TripName { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public string PaidByName { get; set; } = string.Empty;

    public DateOnly Date { get; set; }

    public string Category { get; set; } = "Інше";
}

public class TripSettlementsResponse
{
    public int TripId { get; set; }

    public string TripName { get; set; } = string.Empty;

    public string Destination { get; set; } = string.Empty;

    public decimal RemainingAmount { get; set; }

    public int CompletedPaymentCount { get; set; }

    public List<SettlementResponse> Settlements { get; set; } = new();
}
