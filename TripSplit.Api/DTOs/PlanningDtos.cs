namespace TripSplit.Api.DTOs;

public class ShareRequest
{
    public int ParticipantId { get; set; }

    public decimal? Amount { get; set; }

    public decimal? Percent { get; set; }
}

public class BudgetResponse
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

public class ActivityRequest
{
    public DateOnly Date { get; set; }

    public TimeOnly? Time { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Place { get; set; } = string.Empty;

    public string Category { get; set; } = "Інше";

    public string Notes { get; set; } = string.Empty;

    public decimal? EstimatedCost { get; set; }

    public bool IsCompleted { get; set; }
}

public class ChecklistRequest
{
    public string Title { get; set; } = string.Empty;

    public string Category { get; set; } = "Інше";

    public bool IsCompleted { get; set; }
}

public class SettlementComparisonResponse
{
    public int GreedyTransactionCount { get; set; }

    public int? ExactTransactionCount { get; set; }

    public int SavedTransactions { get; set; }

    public long GreedyElapsedMilliseconds { get; set; }

    public long ExactElapsedMilliseconds { get; set; }

    public bool ExactSearchCompleted { get; set; }

    public int ActiveParticipantCount { get; set; }

    public string Note { get; set; } = string.Empty;

    public List<SettlementResponse> GreedySettlements { get; set; } = [];

    public List<SettlementResponse> ExactSettlements { get; set; } = [];
}

public class StatsResponse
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
