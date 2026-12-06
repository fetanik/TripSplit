namespace TripSplit.Models;

public class ChartSlice
{
    public string Label { get; init; } = string.Empty;

    public decimal Value { get; init; }

    public string AmountText { get; init; } = string.Empty;

    public string ColorHex { get; init; } = "#4A914D";

    public DateOnly? SortDate { get; init; }
}
