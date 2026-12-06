using TripSplit.Services;

namespace TripSplit.Models;

public class BalanceResult
{
    public decimal TotalExpenses { get; set; }

    public List<ParticipantBalance> Balances { get; set; } = new();

    public List<Settlement> Settlements { get; set; } = new();

    public List<SettlementPaymentRecord> Payments { get; set; } = new();

    public string TotalExpensesText =>
        UiFormat.Money(TotalExpenses);
}

public class ParticipantBalance
{
    public int ParticipantId { get; set; }

    public string ParticipantName { get; set; } = string.Empty;

    public decimal Paid { get; set; }

    public decimal Owed { get; set; }

    public decimal RepaymentsSent { get; set; }

    public decimal RepaymentsReceived { get; set; }

    public decimal Balance { get; set; }

    public string Initial =>
        UiFormat.Initial(ParticipantName);

    public double BarWidth { get; set; } = 16;

    public string PaidText =>
        $"Сплачено: {UiFormat.Money(Paid)}";

    public string OwedText =>
        $"Частка: {UiFormat.Money(Owed)}";

    public string BalanceText
    {
        get
        {
            if (Balance > 0)
                return $"+{UiFormat.Money(Balance)}";

            return UiFormat.Money(Balance);
        }
    }

    public string BalanceDescription
    {
        get
        {
            if (Balance > 0)
                return "Має отримати";

            if (Balance < 0)
                return "Має сплатити";

            return "Розраховано";
        }
    }
}

public class Settlement
{
    public int FromParticipantId { get; set; }

    public string FromParticipantName { get; set; } = string.Empty;

    public int ToParticipantId { get; set; }

    public string ToParticipantName { get; set; } = string.Empty;

    public string? ToPaymentLink { get; set; }

    public decimal Amount { get; set; }

    public bool HasPaymentLink =>
        !string.IsNullOrWhiteSpace(ToPaymentLink);

    public string FromInitial =>
        UiFormat.Initial(FromParticipantName);

    public string ToInitial =>
        UiFormat.Initial(ToParticipantName);

    public string TransferText =>
        $"{FromParticipantName} → {ToParticipantName}";

    public string AmountText =>
        UiFormat.Money(Amount);
}

public class SettlementPaymentRecord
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

    public string TransferText =>
        $"{FromParticipantName} → {ToParticipantName}";

    public string AmountText =>
        UiFormat.Money(Amount);

    public string DateText =>
        UiFormat.Date(DateOnly.FromDateTime(PaidAt.UtcDateTime));

    public string DisplayNote =>
        string.IsNullOrWhiteSpace(Note) || Note.Trim() == CourseNote.Marker
            ? string.Empty
            : Note;

    public bool HasNote =>
        !string.IsNullOrWhiteSpace(DisplayNote);
}