using System.Reflection;
using TripSplit.Api.DTOs;
using Xunit;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using TripSplit.Api.Controllers;
using TripSplit.Api.Data;
using TripSplit.Api.Models;
using TripSplit.Api.Services;

namespace TripSplit.Api.Tests;

public class AlgorithmTests
{
    [Fact]
    public void SplitAmount_900_among_3()
    {
        var shares = Split(900m, 3);

        Assert.Equal([300m, 300m, 300m], shares);
        Assert.Equal(900m, shares.Sum());
    }

    [Fact]
    public void SplitAmount_1000_among_3()
    {
        var shares = Split(1000m, 3);

        Assert.Equal([333.34m, 333.33m, 333.33m], shares);
        Assert.Equal(1000m, shares.Sum());
    }

    [Fact]
    public void SplitAmount_600_among_2()
    {
        var shares = Split(600m, 2);

        Assert.Equal([300m, 300m], shares);
        Assert.Equal(600m, shares.Sum());
    }

    [Fact]
    public void BuildBalances_without_repayments()
    {
        var balances = TripLedger.BuildBalances(
            People(),
            Expenses(),
            Shares(),
            []);

        Assert.Equal(
            [("Марія", -400m), ("Аня", -1700m), ("Олег", 2100m)],
            balances
                .OrderBy(item => item.ParticipantId)
                .Select(item => (item.ParticipantName, item.Balance))
                .ToArray());
    }

    [Fact]
    public void BuildBalances_after_repayments()
    {
        var maria = People().Single(item => item.Name == "Марія");
        var anna = People().Single(item => item.Name == "Аня");
        var oleg = People().Single(item => item.Name == "Олег");

        var balances = TripLedger.BuildBalances(
            People(),
            Expenses(),
            Shares(),
            [
                new SettlementPayment
                {
                    FromParticipantId = maria.Id,
                    ToParticipantId = oleg.Id,
                    Amount = 1700m
                },
                new SettlementPayment
                {
                    FromParticipantId = anna.Id,
                    ToParticipantId = oleg.Id,
                    Amount = 400m
                }
            ]);

        Assert.Equal(
            [("Марія", 1300m), ("Аня", -1300m), ("Олег", 0m)],
            balances
                .OrderBy(item => item.ParticipantId)
                .Select(item => (item.ParticipantName, item.Balance))
                .ToArray());
    }

    [Fact]
    public void CalculateSettlements_five_participants()
    {
        var balances = new[]
        {
            Balance(1, "Учасник 1", 1500m),
            Balance(2, "Учасник 2", 500m),
            Balance(3, "Учасник 3", 0m),
            Balance(4, "Учасник 4", -1000m),
            Balance(5, "Учасник 5", -1000m)
        };

        var settlements = TripLedger.CalculateSettlements(balances.ToList());

        Assert.Equal(
            [
                ("Учасник 4", "Учасник 1", 1000m),
                ("Учасник 5", "Учасник 1", 500m),
                ("Учасник 5", "Учасник 2", 500m)
            ],
            settlements
                .Select(item => (
                    item.FromParticipantName,
                    item.ToParticipantName,
                    item.Amount))
                .ToArray());
    }

    [Fact]
    public async Task CreateTrip_rejects_end_date_before_start()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var database = new AppDbContext(options);
        var controller = new TripsController(database, new TestHostEnvironment());
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(
                    new ClaimsIdentity(
                        [
                            new Claim(ClaimTypes.NameIdentifier, "test-user")
                        ],
                        "test"))
            }
        };

        var result = await controller.CreateTrip(new Trip
        {
            Name = "Контрольна подорож",
            Destination = "Львів",
            StartDate = new DateOnly(2026, 6, 10),
            EndDate = new DateOnly(2026, 6, 1)
        });

        var badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal(
            "Дата завершення не може бути раніше дати початку.",
            badRequest.Value);
        Assert.Empty(database.Trips);
    }

    private static List<decimal> Split(decimal amount, int participantCount)
    {
        var method = typeof(ExpensesController).GetMethod(
            "SplitAmount",
            BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(method);

        var shares = method.Invoke(null, [amount, participantCount]);

        return Assert.IsType<List<decimal>>(shares);
    }

    private static List<Participant> People() =>
    [
        new() { Id = 1, Name = "Марія" },
        new() { Id = 2, Name = "Аня" },
        new() { Id = 3, Name = "Олег" }
    ];

    private static List<Expense> Expenses() =>
    [
        new() { PaidByParticipantId = 1, Amount = 3000m },
        new() { PaidByParticipantId = 2, Amount = 1700m },
        new() { PaidByParticipantId = 3, Amount = 5200m }
    ];

    private static List<ExpenseShare> Shares() =>
    [
        new() { ParticipantId = 1, ShareAmount = 3400m },
        new() { ParticipantId = 2, ShareAmount = 3400m },
        new() { ParticipantId = 3, ShareAmount = 3100m }
    ];

    private static ParticipantBalanceResponse Balance(
        int id,
        string name,
        decimal amount) =>
        new()
        {
            ParticipantId = id,
            ParticipantName = name,
            Balance = amount
        };

    private sealed class TestHostEnvironment : IWebHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Development";

        public string ApplicationName { get; set; } = "TripSplit.Api.Tests";

        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

        public IFileProvider ContentRootFileProvider { get; set; } =
            new NullFileProvider();

        public string WebRootPath { get; set; } = AppContext.BaseDirectory;

        public IFileProvider WebRootFileProvider { get; set; } =
            new NullFileProvider();
    }
}
