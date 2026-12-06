using TripSplit.Services;

namespace TripSplit.Models;

public class OwnerExpense
{

    public int Id { get; set; }

    public int TripId { get; set; }

    public string TripName { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public string PaidByName { get; set; } = string.Empty;

    public DateOnly Date { get; set; }

    public string Category { get; set; } = "Інше";

    public string AmountText =>
        UiFormat.Money(Amount);

    public string MetaText =>
        $"{TripName} · {PaidByName} · {UiFormat.Date(Date)}";

    public string Icon =>
        string.Empty;
}

public class TripSettlementGroup
{
    public int TripId { get; set; }

    public string TripName { get; set; } = string.Empty;

    public string Destination { get; set; } = string.Empty;

    public decimal RemainingAmount { get; set; }

    public int CompletedPaymentCount { get; set; }

    public List<Settlement> Settlements { get; set; } = new();

    public string RemainingText =>
        $"Залишилось: {UiFormat.Money(RemainingAmount)}";

    public bool HasCompletedPayments =>
        CompletedPaymentCount > 0;

    public string CompletedText
    {
        get
        {
            var count = CompletedPaymentCount;
            var lastTwo = count % 100;
            var last = count % 10;

            if (lastTwo is >= 11 and <= 14)
                return $"Виконано {count} переказів";

            if (last == 1)
                return $"Виконано {count} переказ";

            if (last is >= 2 and <= 4)
                return $"Виконано {count} перекази";

            return $"Виконано {count} переказів";
        }
    }

    public bool HasTransfers =>
        Settlements.Count > 0;

    public bool IsSettled =>
        !HasTransfers;

    public string CountText
    {
        get
        {
            var count = Settlements.Count;
            var lastTwo = count % 100;
            var last = count % 10;

            if (lastTwo is >= 11 and <= 14)
                return $"{count} рекомендованих переказів";

            if (last == 1)
                return $"{count} рекомендований переказ";

            if (last is >= 2 and <= 4)
                return $"{count} рекомендовані перекази";

            return $"{count} рекомендованих переказів";
        }
    }
}

public class TripExpenseFilter
{
    public TripExpenseFilter(int? tripId, string title)
    {
        TripId = tripId;
        Title = title;
    }

    public int? TripId { get; }

    public string Title { get; }
}

public class TripSpendBar
{
    public string TripName { get; set; } = string.Empty;

    public string AmountText { get; set; } = string.Empty;

    public double BarWidth { get; set; }
}
