namespace TripSplit.Api.Models;

public class ChecklistItem
{
    public int Id { get; set; }

    public int TripId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Category { get; set; } = "Інше";

    public bool IsCompleted { get; set; }

    public int SortOrder { get; set; }
}
