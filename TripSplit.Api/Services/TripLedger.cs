using TripSplit.Api.DTOs;
using TripSplit.Api.Models;

namespace TripSplit.Api.Services;

public static class TripLedger
{
    public static List<ParticipantBalanceResponse> BuildBalances(
        IEnumerable<Participant> participants,
        IEnumerable<Expense> expenses,
        IEnumerable<ExpenseShare> shares,
        IEnumerable<SettlementPayment> payments)
    {
        var expenseList = expenses.ToList();
        var shareList = shares.ToList();
        var paymentList = payments.ToList();
        var balances = new List<ParticipantBalanceResponse>();

        foreach (var participant in participants.OrderBy(item => item.Name))
        {
            var paid = expenseList
                .Where(expense =>
                    expense.PaidByParticipantId == participant.Id)
                .Sum(expense => expense.Amount);

            var owed = shareList
                .Where(share => share.ParticipantId == participant.Id)
                .Sum(share => share.ShareAmount);

            var sent = paymentList
                .Where(payment =>
                    payment.FromParticipantId == participant.Id)
                .Sum(payment => payment.Amount);

            var received = paymentList
                .Where(payment =>
                    payment.ToParticipantId == participant.Id)
                .Sum(payment => payment.Amount);

            balances.Add(new ParticipantBalanceResponse
            {
                ParticipantId = participant.Id,
                ParticipantName = participant.Name,
                Paid = decimal.Round(paid, 2),
                Owed = decimal.Round(owed, 2),
                RepaymentsSent = decimal.Round(sent, 2),
                RepaymentsReceived = decimal.Round(received, 2),
                Balance = decimal.Round(
                    paid - owed + sent - received,
                    2)
            });
        }

        return balances;
    }

    public static List<SettlementResponse> CalculateSettlements(
        List<ParticipantBalanceResponse> balances)
    {
        var creditors = balances
            .Where(balance => balance.Balance > 0)
            .Select(balance => new BalanceItem
            {
                ParticipantId = balance.ParticipantId,
                ParticipantName = balance.ParticipantName,
                Amount = balance.Balance
            })
            .OrderByDescending(item => item.Amount)
            .ToList();

        var debtors = balances
            .Where(balance => balance.Balance < 0)
            .Select(balance => new BalanceItem
            {
                ParticipantId = balance.ParticipantId,
                ParticipantName = balance.ParticipantName,
                Amount = -balance.Balance
            })
            .OrderByDescending(item => item.Amount)
            .ToList();

        var settlements = new List<SettlementResponse>();
        var debtorIndex = 0;
        var creditorIndex = 0;

        while (
            debtorIndex < debtors.Count &&
            creditorIndex < creditors.Count)
        {
            var debtor = debtors[debtorIndex];
            var creditor = creditors[creditorIndex];
            var amount = decimal.Round(
                Math.Min(debtor.Amount, creditor.Amount),
                2);

            if (amount > 0)
            {
                settlements.Add(new SettlementResponse
                {
                    FromParticipantId = debtor.ParticipantId,
                    FromParticipantName = debtor.ParticipantName,
                    ToParticipantId = creditor.ParticipantId,
                    ToParticipantName = creditor.ParticipantName,
                    Amount = amount
                });
            }

            debtor.Amount -= amount;
            creditor.Amount -= amount;

            if (debtor.Amount == 0)
                debtorIndex++;

            if (creditor.Amount == 0)
                creditorIndex++;
        }

        return settlements;
    }

    private sealed class BalanceItem
    {
        public int ParticipantId { get; set; }

        public string ParticipantName { get; set; } = string.Empty;

        public decimal Amount { get; set; }
    }
}
