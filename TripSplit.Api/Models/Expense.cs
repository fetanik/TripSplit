namespace TripSplit.Api.Models;

public class Expense
{
    public int Id { get; set; }

    public int TripId { get; set; }

    public string Title { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public int PaidByParticipantId { get; set; }

    public DateOnly Date { get; set; }

    public string Note { get; set; } = string.Empty;

    public string Category { get; set; } = "Інше";

    public string SplitMode { get; set; } = "equal";
}