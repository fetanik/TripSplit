namespace TripSplit.Api.Services;

public static class ExpenseSplit
{
    public const string Equal = "equal";
    public const string Amounts = "amounts";
    public const string Percents = "percents";

    public readonly record struct Draft(
        int ParticipantId,
        decimal Amount,
        decimal? Percent);

    public static List<decimal> SplitEqual(
        decimal amount,
        int participantCount)
    {
        if (participantCount <= 0)
            throw new ArgumentOutOfRangeException(nameof(participantCount));

        var totalCents = ToCents(amount);
        var baseCents = totalCents / participantCount;
        var remainder = totalCents % participantCount;
        var result = new List<decimal>(participantCount);

        for (var i = 0; i < participantCount; i++)
        {
            var cents = baseCents + (i < remainder ? 1 : 0);
            result.Add(cents / 100m);
        }

        return result;
    }

    public static List<decimal> SplitByPercents(
        decimal amount,
        IReadOnlyList<decimal> percents)
    {
        var totalCents = ToCents(amount);
        var exact = percents
            .Select(percent => totalCents * percent / 100m)
            .ToArray();
        var floors = exact
            .Select(value => (long)decimal.Floor(value))
            .ToArray();
        var left = totalCents - floors.Sum();
        var order = Enumerable.Range(0, percents.Count)
            .OrderByDescending(index => exact[index] - floors[index])
            .ThenBy(index => index)
            .ToArray();

        for (var extra = 0; extra < left; extra++)
            floors[order[extra]]++;

        return floors.Select(cents => cents / 100m).ToList();
    }

    public static bool TryBuild(
        decimal amount,
        string? requestedMode,
        IReadOnlyList<int>? participantIds,
        IReadOnlyList<ShareInput>? customShares,
        out string mode,
        out List<Draft> drafts,
        out string? error)
    {
        mode = NormalizeMode(requestedMode);
        drafts = [];
        error = null;

        if (mode.Length == 0)
        {
            error = "Невідомий режим розподілу.";
            return false;
        }

        if (mode == Equal)
        {
            var ids = (participantIds ?? [])
                .Distinct()
                .ToList();

            if (ids.Count == 0)
            {
                error =
                    "Оберіть хоча б одного учасника для розподілу витрати.";
                return false;
            }

            var shares = SplitEqual(amount, ids.Count);
            drafts = ids
                .Select((id, index) => new Draft(id, shares[index], null))
                .ToList();
            return true;
        }

        var rows = customShares ?? [];
        if (rows.Count == 0)
        {
            error = "Вкажіть частку кожного учасника.";
            return false;
        }

        if (rows.Select(row => row.ParticipantId).Distinct().Count() != rows.Count)
        {
            error = "Учасник не може бути вказаний у розподілі двічі.";
            return false;
        }

        if (mode == Amounts)
        {
            var built = new List<Draft>();
            foreach (var row in rows)
            {
                var share = decimal.Round(
                    row.Amount ?? 0m,
                    2,
                    MidpointRounding.AwayFromZero);

                if (share <= 0)
                {
                    error = "Сума частки має бути більшою за нуль.";
                    return false;
                }

                built.Add(new Draft(row.ParticipantId, share, null));
            }

            if (built.Sum(item => item.Amount) != amount)
            {
                error = "Сума часток має точно дорівнювати сумі витрати.";
                return false;
            }

            drafts = built;
            return true;
        }

        var percents = new List<decimal>();
        foreach (var row in rows)
        {
            var percent = decimal.Round(
                row.Percent ?? 0m,
                2,
                MidpointRounding.AwayFromZero);

            if (percent <= 0)
            {
                error = "Відсоток учасника має бути більшим за нуль.";
                return false;
            }

            percents.Add(percent);
        }

        if (percents.Sum() != 100m)
        {
            error = "Сума відсотків має становити 100%.";
            return false;
        }

        var amounts = SplitByPercents(amount, percents);
        drafts = rows
            .Select((row, index) =>
                new Draft(row.ParticipantId, amounts[index], percents[index]))
            .ToList();
        return true;
    }

    public static string NormalizeMode(string? requestedMode)
    {
        if (string.IsNullOrWhiteSpace(requestedMode) ||
            string.Equals(requestedMode, Equal, StringComparison.OrdinalIgnoreCase))
            return Equal;

        if (string.Equals(requestedMode, Amounts, StringComparison.OrdinalIgnoreCase))
            return Amounts;

        if (string.Equals(requestedMode, Percents, StringComparison.OrdinalIgnoreCase))
            return Percents;

        return string.Empty;
    }

    public static long ToCents(decimal amount) =>
        (long)decimal.Round(
            amount * 100m,
            0,
            MidpointRounding.AwayFromZero);

    public readonly record struct ShareInput(
        int ParticipantId,
        decimal? Amount,
        decimal? Percent);
}
