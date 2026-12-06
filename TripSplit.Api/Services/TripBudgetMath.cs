namespace TripSplit.Api.Services;

public static class TripBudgetMath
{
    public readonly record struct Snapshot(
        decimal Spent,
        decimal? Budget,
        decimal? Remaining,
        decimal? UsedPercent,
        bool Warning,
        bool Overspent);

    public static Snapshot Calculate(decimal? budget, decimal spent)
    {
        spent = decimal.Round(spent, 2, MidpointRounding.AwayFromZero);

        if (budget is null)
            return new Snapshot(spent, null, null, null, false, false);

        var planned = decimal.Round(
            budget.Value,
            2,
            MidpointRounding.AwayFromZero);
        var remaining = decimal.Round(
            planned - spent,
            2,
            MidpointRounding.AwayFromZero);
        var used = planned == 0m
            ? (spent > 0m ? 100m : 0m)
            : decimal.Round(
                spent / planned * 100m,
                2,
                MidpointRounding.AwayFromZero);
        var spentCents = ExpenseSplit.ToCents(spent);
        var budgetCents = ExpenseSplit.ToCents(planned);
        var warning = budgetCents > 0 &&
                      spentCents * 100 >= budgetCents * 80 &&
                      spentCents <= budgetCents;
        var overspent = spentCents > budgetCents;

        return new Snapshot(
            spent,
            planned,
            remaining,
            used,
            warning,
            overspent);
    }
}
