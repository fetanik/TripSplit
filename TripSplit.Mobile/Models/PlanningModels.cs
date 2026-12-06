namespace TripSplit.Models;

public class BudgetSummary
{
    public decimal Spent { get; set; }

    public decimal? Budget { get; set; }

    public decimal? Remaining { get; set; }

    public decimal? UsedPercent { get; set; }

    public bool HasBudget { get; set; }

    public bool Warning { get; set; }

    public bool Overspent { get; set; }

    public string Message { get; set; } = string.Empty;
}

public class SettlementComparison
{
    public int GreedyTransactionCount { get; set; }

    public int? ExactTransactionCount { get; set; }

    public int SavedTransactions { get; set; }

    public long GreedyElapsedMilliseconds { get; set; }

    public long ExactElapsedMilliseconds { get; set; }

    public bool ExactSearchCompleted { get; set; }

    public string Note { get; set; } = string.Empty;
}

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

    public string WhenText =>
        Time is null
            ? Date.ToString("dd.MM.yyyy")
            : $"{Date:dd.MM.yyyy} {Time:HH\\:mm}";

    public string TimeLabel =>
        Time is null ? "—" : Time.Value.ToString("HH:mm");

    public string PlaceLine =>
        string.IsNullOrWhiteSpace(Place)
            ? Category
            : $"{Place} · {Category}";

    public string StatusLabel =>
        IsCompleted ? "Виконано" : "Заплановано";

    public string IconName => Category switch
    {
        "Транспорт" => "plane",
        "Харчування" => "receipt",
        "Покупки" => "wallet",
        "Розваги" => "sparkles",
        "Проживання" => "pin",
        _ => "calendar"
    };

    public string CostText =>
        EstimatedCost is null
            ? string.Empty
            : Services.UiFormat.Money(EstimatedCost.Value);

    public string StatusText =>
        IsCompleted ? "Скасувати" : "Виконано";

    public string CompletionMark =>
        IsCompleted ? "Виконано" : string.Empty;
}

public class TripStats
{
    public decimal TotalSpent { get; set; }

    public decimal TotalBudget { get; set; }

    public decimal OutstandingDebt { get; set; }

    public decimal Repaid { get; set; }

    public decimal LargestExpense { get; set; }

    public string LargestExpenseTitle { get; set; } = string.Empty;

    public decimal AveragePerParticipant { get; set; }

    public List<NamedAmount> ByCategory { get; set; } = [];

    public List<NamedAmount> ByDay { get; set; } = [];
}

public class NamedAmount
{
    public string Name { get; set; } = string.Empty;

    public decimal Amount { get; set; }
}

public class ChecklistItem
{
    public int Id { get; set; }

    public int TripId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Category { get; set; } = "Інше";

    public bool IsCompleted { get; set; }
}
