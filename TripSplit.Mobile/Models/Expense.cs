using TripSplit.Services;

namespace TripSplit.Models;

public class Expense
{
    public int Id { get; set; }

    public int TripId { get; set; }

    public string Title { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public int PaidByParticipantId { get; set; }

    public string PaidByName { get; set; } = string.Empty;

    public DateOnly Date { get; set; }

    public string Note { get; set; } = string.Empty;

    public string Category { get; set; } = "Інше";

    public string SplitMode { get; set; } = "equal";

    public List<ExpenseShare> Shares { get; set; } = new();

    public string AmountText =>
        UiFormat.Money(Amount);

    public string DateText =>
        UiFormat.Date(Date);

    public string PaidByText =>
        $"Сплатив(ла): {PaidByName}";

    public string MetaText =>
        $"{PaidByText} · {DateText}";

    public string Initial =>
        UiFormat.Initial(PaidByName);

    public string DisplayNote =>
        Note.Trim() == CourseNote.Marker
            ? string.Empty
            : Note;

    public bool HasNote =>
        !string.IsNullOrWhiteSpace(DisplayNote);
}