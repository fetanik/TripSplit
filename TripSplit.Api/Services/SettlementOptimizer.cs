using System.Diagnostics;
using TripSplit.Api.DTOs;

namespace TripSplit.Api.Services;

public static class SettlementOptimizer
{
    public const int MaxParticipants = 10;
    public const int MaxNodes = 200_000;

    public static SettlementComparisonResponse Compare(
        IReadOnlyList<ParticipantBalanceResponse> balances)
    {
        var inputs = balances
            .Select(item => (
                item.ParticipantId,
                item.ParticipantName,
                item.Balance))
            .ToList();

        var greedyWatch = Stopwatch.StartNew();
        var greedy = TripLedger.CalculateSettlements(balances.ToList());
        greedyWatch.Stop();

        var active = inputs.Count(item => item.Balance != 0m);
        var exactWatch = Stopwatch.StartNew();
        var exact = TryExact(inputs, out var completed, out var note);
        exactWatch.Stop();

        if (!completed)
            exact = greedy;

        return new SettlementComparisonResponse
        {
            GreedyTransactionCount = greedy.Count,
            ExactTransactionCount = completed ? exact.Count : null,
            SavedTransactions = completed
                ? Math.Max(0, greedy.Count - exact.Count)
                : 0,
            GreedyElapsedMilliseconds = greedyWatch.ElapsedMilliseconds,
            ExactElapsedMilliseconds = exactWatch.ElapsedMilliseconds,
            ExactSearchCompleted = completed,
            ActiveParticipantCount = active,
            Note = note,
            GreedySettlements = greedy,
            ExactSettlements = completed ? exact : []
        };
    }

    private static List<SettlementResponse> TryExact(
        List<(int Id, string Name, decimal Balance)> inputs,
        out bool completed,
        out string note)
    {
        var people = inputs
            .Where(item => item.Balance != 0m)
            .OrderBy(item => item.Id)
            .ToList();

        if (people.Count > MaxParticipants)
        {
            completed = false;
            note =
                "Точний пошук не завершено: учасників із ненульовим балансом більше за 10. Показано жадібний результат.";
            return [];
        }

        var cents = people
            .Select(item => ExpenseSplit.ToCents(item.Balance))
            .ToArray();

        if (cents.Sum() != 0)
        {
            completed = false;
            note =
                "Точний пошук не завершено: баланси не сходяться до нуля.";
            return [];
        }

        var best = int.MaxValue;
        var bestPath = new List<(int From, int To, long Cents)>();
        var path = new List<(int From, int To, long Cents)>();
        var nodes = 0;
        var aborted = false;

        void Search(int count)
        {
            if (aborted || count >= best)
                return;

            nodes++;
            if (nodes > MaxNodes)
            {
                aborted = true;
                return;
            }

            var index = Array.FindIndex(cents, value => value != 0);
            if (index < 0)
            {
                best = count;
                bestPath = path.ToList();
                return;
            }

            for (var other = 0; other < cents.Length; other++)
            {
                if (other == index || cents[index] * cents[other] >= 0)
                    continue;

                var transfer = Math.Min(
                    Math.Abs(cents[index]),
                    Math.Abs(cents[other]));
                var from = cents[index] < 0 ? index : other;
                var to = cents[index] < 0 ? other : index;

                cents[from] += transfer;
                cents[to] -= transfer;
                path.Add((from, to, transfer));
                Search(count + 1);
                path.RemoveAt(path.Count - 1);
                cents[from] -= transfer;
                cents[to] += transfer;

                if (aborted)
                    return;
            }
        }

        Search(0);
        completed = !aborted && best != int.MaxValue;
        note = completed
            ? "Точний пошук завершено. Це мінімальна кількість переказів для цих балансів."
            : "Точний пошук не завершено в межах ліміту. Показано жадібний результат, його не слід вважати глобально оптимальним.";

        if (!completed)
            return [];

        return bestPath
            .Select(step => new SettlementResponse
            {
                FromParticipantId = people[step.From].Id,
                FromParticipantName = people[step.From].Name,
                ToParticipantId = people[step.To].Id,
                ToParticipantName = people[step.To].Name,
                Amount = step.Cents / 100m
            })
            .ToList();
    }
}
