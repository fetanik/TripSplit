namespace TripSplit.Api.Models;

public class TripActivity
{
    public int Id { get; set; }

    public int TripId { get; set; }

    public DateOnly Date { get; set; }

    public TimeOnly? Time { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Place { get; set; } = string.Empty;

    public string Category { get; set; } = "Інше";

    public string Notes { get; set; } = string.Empty;

    public decimal? EstimatedCost { get; set; }

    public bool IsCompleted { get; set; }
}
