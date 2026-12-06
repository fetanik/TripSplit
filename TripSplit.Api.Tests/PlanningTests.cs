using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TripSplit.Api.Controllers;
using TripSplit.Api.Data;
using TripSplit.Api.DTOs;
using TripSplit.Api.Models;
using TripSplit.Api.Services;
using Xunit;

namespace TripSplit.Api.Tests;

public class PlanningTests
{
    [Fact]
    public void Percents_round_to_cents_without_losing_money()
    {
        var shares = ExpenseSplit.SplitByPercents(10m, [33.34m, 33.33m, 33.33m]);

        Assert.Equal(10m, shares.Sum());
        Assert.All(shares, share => Assert.Equal(share, decimal.Round(share, 2)));
    }

    [Fact]
    public void Amount_split_rejects_mismatch()
    {
        var ok = ExpenseSplit.TryBuild(
            10m,
            ExpenseSplit.Amounts,
            [],
            [
                new ExpenseSplit.ShareInput(1, 4m, null),
                new ExpenseSplit.ShareInput(2, 5m, null)
            ],
            out _,
            out _,
            out var error);

        Assert.False(ok);
        Assert.Equal("Сума часток має точно дорівнювати сумі витрати.", error);
    }

    [Fact]
    public void Percent_split_rejects_total_other_than_100()
    {
        var ok = ExpenseSplit.TryBuild(
            10m,
            ExpenseSplit.Percents,
            [],
            [
                new ExpenseSplit.ShareInput(1, null, 40m),
                new ExpenseSplit.ShareInput(2, null, 40m)
            ],
            out _,
            out _,
            out var error);

        Assert.False(ok);
        Assert.Equal("Сума відсотків має становити 100%.", error);
    }

    [Fact]
    public void Equal_split_of_legacy_request_keeps_first_remainder()
    {
        var ok = ExpenseSplit.TryBuild(
            1000m,
            null,
            [1, 2, 3],
            [],
            out var mode,
            out var drafts,
            out var error);

        Assert.True(ok);
        Assert.Null(error);
        Assert.Equal(ExpenseSplit.Equal, mode);
        Assert.Equal([333.34m, 333.33m, 333.33m], drafts.Select(item => item.Amount));
    }

    [Fact]
    public void Budget_warns_at_80_percent_and_ignores_nothing_but_expenses()
    {
        var warning = TripBudgetMath.Calculate(100m, 80m);
        var under = TripBudgetMath.Calculate(100m, 79.99m);
        var over = TripBudgetMath.Calculate(100m, 100.01m);
        var none = TripBudgetMath.Calculate(null, 50m);

        Assert.True(warning.Warning);
        Assert.False(warning.Overspent);
        Assert.Equal(20m, warning.Remaining);
        Assert.False(under.Warning);
        Assert.True(over.Overspent);
        Assert.Equal(-0.01m, over.Remaining);
        Assert.False(none.Warning);
        Assert.Null(none.Budget);
    }

    [Fact]
    public void Partial_repayment_reduces_only_the_paid_part()
    {
        var balances = TripLedger.BuildBalances(
            [new Participant { Id = 1, Name = "Аня" }, new Participant { Id = 2, Name = "Олег" }],
            [new Expense { Amount = 100m, PaidByParticipantId = 1 }],
            [
                new ExpenseShare { ParticipantId = 1, ShareAmount = 50m },
                new ExpenseShare { ParticipantId = 2, ShareAmount = 50m }
            ],
            [
                new SettlementPayment
                {
                    FromParticipantId = 2,
                    ToParticipantId = 1,
                    Amount = 20m
                }
            ]);

        Assert.Equal(30m, balances.Single(item => item.ParticipantId == 1).Balance);
        Assert.Equal(-30m, balances.Single(item => item.ParticipantId == 2).Balance);
    }

    [Fact]
    public void Exact_search_beats_greedy_on_known_balances()
    {
        var balances = new List<ParticipantBalanceResponse>
        {
            Balance(1, "Олег", 40m),
            Balance(2, "Марія", 20m),
            Balance(3, "Аня", -30m),
            Balance(4, "Ігор", -20m),
            Balance(5, "Остап", -10m)
        };

        var comparison = SettlementOptimizer.Compare(balances);

        Assert.True(comparison.ExactSearchCompleted);
        Assert.True(comparison.ExactTransactionCount < comparison.GreedyTransactionCount);
        Assert.Equal(
            comparison.GreedyTransactionCount - comparison.ExactTransactionCount,
            comparison.SavedTransactions);
        AssertSettled(comparison.GreedySettlements, balances);
        AssertSettled(comparison.ExactSettlements, balances);
    }

    [Fact]
    public void Greedy_is_optimal_for_two_people()
    {
        var balances = new List<ParticipantBalanceResponse>
        {
            Balance(1, "Аня", 15m),
            Balance(2, "Олег", -15m)
        };

        var comparison = SettlementOptimizer.Compare(balances);

        Assert.True(comparison.ExactSearchCompleted);
        Assert.Equal(1, comparison.GreedyTransactionCount);
        Assert.Equal(1, comparison.ExactTransactionCount);
        Assert.Equal(0, comparison.SavedTransactions);
    }

    [Fact]
    public void Csv_escapes_quotes_and_keeps_ukrainian_text()
    {
        var csv = CsvReport.Escape("Львів, \"Карпати\"");

        Assert.Equal("\"Львів, \"\"Карпати\"\"\"", csv);
    }

    [Fact]
    public async Task Activity_outside_trip_dates_is_rejected()
    {
        await using var database = CreateDatabase();
        database.Trips.Add(new Trip
        {
            Id = 1,
            Name = "Тест",
            Destination = "Львів",
            OwnerUserId = "owner",
            StartDate = new DateOnly(2026, 6, 1),
            EndDate = new DateOnly(2026, 6, 10)
        });
        await database.SaveChangesAsync();
        var controller = new ActivitiesController(database);
        controller.ControllerContext = Context("owner");

        var result = await controller.Create(1, new ActivityRequest
        {
            Title = "Пізній виїзд",
            Date = new DateOnly(2026, 6, 11)
        });

        var badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Contains("періоду подорожі", badRequest.Value?.ToString());
    }

    [Fact]
    public async Task Foreign_user_cannot_read_another_trip_budget()
    {
        await using var database = CreateDatabase();
        database.Trips.Add(new Trip
        {
            Id = 4,
            Name = "Чужа",
            Destination = "Одеса",
            OwnerUserId = "owner",
            StartDate = new DateOnly(2026, 7, 1),
            EndDate = new DateOnly(2026, 7, 2)
        });
        await database.SaveChangesAsync();
        var controller = new InsightsController(database);
        controller.ControllerContext = Context("intruder");

        var result = await controller.GetBudget(4);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public void Uneven_shares_change_balances()
    {
        var balances = TripLedger.BuildBalances(
            [new Participant { Id = 1, Name = "Аня" }, new Participant { Id = 2, Name = "Олег" }],
            [new Expense { Id = 1, Amount = 100m, PaidByParticipantId = 1 }],
            [
                new ExpenseShare { ExpenseId = 1, ParticipantId = 1, ShareAmount = 20m },
                new ExpenseShare { ExpenseId = 1, ParticipantId = 2, ShareAmount = 80m }
            ],
            []);

        Assert.Equal(80m, balances.Single(item => item.ParticipantId == 1).Balance);
        Assert.Equal(-80m, balances.Single(item => item.ParticipantId == 2).Balance);
    }

    private static void AssertSettled(
        IEnumerable<SettlementResponse> transfers,
        IReadOnlyList<ParticipantBalanceResponse> balances)
    {
        var map = balances.ToDictionary(item => item.ParticipantId, item => item.Balance);
        foreach (var transfer in transfers)
        {
            map[transfer.FromParticipantId] += transfer.Amount;
            map[transfer.ToParticipantId] -= transfer.Amount;
        }

        Assert.All(map.Values, value => Assert.Equal(0m, value));
    }

    private static ParticipantBalanceResponse Balance(int id, string name, decimal amount) =>
        new()
        {
            ParticipantId = id,
            ParticipantName = name,
            Balance = amount
        };

    private static AppDbContext CreateDatabase()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    private static ControllerContext Context(string userId) =>
        new()
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(
                    new ClaimsIdentity(
                        [new Claim(ClaimTypes.NameIdentifier, userId)],
                        "test"))
            }
        };
}
