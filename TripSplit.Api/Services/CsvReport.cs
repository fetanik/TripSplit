using System.Globalization;
using System.Text;
using TripSplit.Api.DTOs;
using TripSplit.Api.Models;

namespace TripSplit.Api.Services;

public static class CsvReport
{
    public static string Build(
        Trip trip,
        TripBudgetMath.Snapshot budget,
        IReadOnlyList<Participant> participants,
        IReadOnlyList<Expense> expenses,
        IReadOnlyList<ExpenseShare> shares,
        IReadOnlyList<ParticipantBalanceResponse> balances,
        IReadOnlyList<SettlementPayment> payments,
        IReadOnlyList<SettlementResponse> transfers)
    {
        var culture = CultureInfo.GetCultureInfo("uk-UA");
        var builder = new StringBuilder();
        builder.AppendLine("Розділ,Поле,Значення");
        Row(builder, "Подорож", "Назва", trip.Name);
        Row(builder, "Подорож", "Місце", trip.Destination);
        Row(builder, "Подорож", "Початок", trip.StartDate.ToString("dd.MM.yyyy", culture));
        Row(builder, "Подорож", "Завершення", trip.EndDate.ToString("dd.MM.yyyy", culture));
        Row(builder, "Бюджет", "План", Money(budget.Budget, culture));
        Row(builder, "Бюджет", "Фактичні витрати", Money(budget.Spent, culture));
        Row(
            builder,
            "Бюджет",
            budget.Overspent ? "Перевитрати" : "Залишок",
            budget.Budget is null
                ? ""
                : Money(
                    budget.Overspent
                        ? decimal.Round(-budget.Remaining!.Value, 2)
                        : budget.Remaining,
                    culture));

        foreach (var participant in participants.OrderBy(item => item.Name))
            Row(builder, "Учасник", participant.Name, participant.Id.ToString(culture));

        var names = participants.ToDictionary(item => item.Id, item => item.Name);
        foreach (var expense in expenses.OrderBy(item => item.Date).ThenBy(item => item.Id))
        {
            Row(builder, "Витрата", expense.Title, Money(expense.Amount, culture));
            Row(builder, "Витрата", "Дата", expense.Date.ToString("dd.MM.yyyy", culture));
            Row(builder, "Витрата", "Категорія", expense.Category);
            Row(
                builder,
                "Витрата",
                "Хто сплатив",
                names.GetValueOrDefault(expense.PaidByParticipantId, ""));

            foreach (var share in shares.Where(item => item.ExpenseId == expense.Id))
            {
                Row(
                    builder,
                    "Частка",
                    $"{expense.Title} / {names.GetValueOrDefault(share.ParticipantId, "")}",
                    Money(share.ShareAmount, culture));
            }
        }

        foreach (var balance in balances)
        {
            Row(builder, "Баланс", balance.ParticipantName, Money(balance.Balance, culture));
        }

        foreach (var payment in payments.OrderBy(item => item.PaidAt))
        {
            Row(
                builder,
                "Погашення",
                $"{names.GetValueOrDefault(payment.FromParticipantId, "")} -> {names.GetValueOrDefault(payment.ToParticipantId, "")}",
                Money(payment.Amount, culture));
        }

        foreach (var transfer in transfers)
        {
            Row(
                builder,
                "Потрібний переказ",
                $"{transfer.FromParticipantName} -> {transfer.ToParticipantName}",
                Money(transfer.Amount, culture));
        }

        return builder.ToString();
    }

    public static string Escape(string? value)
    {
        var text = value ?? string.Empty;
        var quote = text.Contains('"') ||
                    text.Contains(',') ||
                    text.Contains(';') ||
                    text.Contains('\n') ||
                    text.Contains('\r');
        text = text.Replace("\"", "\"\"");
        return quote ? $"\"{text}\"" : text;
    }

    private static void Row(
        StringBuilder builder,
        string section,
        string field,
        string? value)
    {
        builder
            .Append(Escape(section))
            .Append(',')
            .Append(Escape(field))
            .Append(',')
            .Append(Escape(value))
            .AppendLine();
    }

    private static string Money(decimal? amount, CultureInfo culture) =>
        amount?.ToString("0.00", culture) ?? "";
}
