using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using TripSplit.Api.Data;
using TripSplit.Api.Models;
using TripSplit.Api.Services;

const string RequestedEmail = "mary.tern@gmail.com";
const string RegisteredEmail = "mery.tern@gmail.com";
const string Marker = "Тестові дані для демонстрації";
const string StatsMarker = "Демонстраційні витрати для статистики";

var delete = args.Any(arg =>
    arg.Equals("--delete", StringComparison.OrdinalIgnoreCase));

var configuration = new ConfigurationBuilder()
    .AddUserSecrets(typeof(AppDbContextFactory).Assembly)
    .Build();

var connectionString = configuration.GetConnectionString("DefaultConnection");

if (string.IsNullOrWhiteSpace(connectionString))
{
    Console.Error.WriteLine(
        "Не знайдено рядок підключення DefaultConnection у секретах API.");
    return 1;
}

try
{
    DatabaseGuard.EnsureExperimentalDatabase(connectionString);
}
catch (InvalidOperationException ex)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}

var options = new DbContextOptionsBuilder<AppDbContext>()
    .UseNpgsql(connectionString)
    .Options;

await using var db = new AppDbContext(options);

if (args.Any(arg =>
        arg.Equals("--course", StringComparison.OrdinalIgnoreCase)))
    return await CourseDemo.RunAsync(db);

if (args.Any(arg =>
        arg.Equals("--stats", StringComparison.OrdinalIgnoreCase)))
    return await SeedStatisticsAsync(db);

var owner = await FindUserAsync(db, RequestedEmail)
    ?? await FindUserAsync(db, RegisteredEmail);

if (owner is null)
{
    Console.Error.WriteLine(
        $"Користувача {RequestedEmail} не знайдено. Обліковий запис не створювався.");
    return 1;
}

if (!string.Equals(owner.Email, RequestedEmail, StringComparison.OrdinalIgnoreCase))
{
    Console.WriteLine(
        $"Обліковий запис {RequestedEmail} відсутній. Використано наявний {owner.Email}. Нового користувача не створено.");
}

var plans = DemoPlans();

if (delete)
    return await DeleteDemoAsync(db, owner.Id, plans);

return await SeedAsync(db, owner.Id, owner.Email ?? RegisteredEmail, plans);

static async Task<int> SeedAsync(
    AppDbContext db,
    string ownerId,
    string ownerEmail,
    IReadOnlyList<DemoTrip> plans)
{
    var names = plans.Select(plan => plan.Name).ToArray();
    var existing = await db.Trips
        .Where(trip =>
            trip.OwnerUserId == ownerId &&
            names.Contains(trip.Name))
        .ToListAsync();

    var skipped = new List<string>();
    var pending = new List<DemoTrip>();

    foreach (var plan in plans)
    {
        var match = existing
            .FirstOrDefault(trip => trip.Name == plan.Name);

        if (match is null)
        {
            pending.Add(plan);
            continue;
        }

        if (await IsPureDemoAsync(db, match.Id))
        {
            skipped.Add($"{plan.Name}: уже є, пропущено");
            continue;
        }

        Console.Error.WriteLine(
            $"Подорож «{plan.Name}» уже існує і містить інші дані. Її не змінено.");
        return 1;
    }

    if (pending.Count == 0)
    {
        Console.WriteLine("Тестові подорожі вже є. Нових записів не додано.");
        foreach (var line in skipped)
            Console.WriteLine(line);

        await PrintExistingAsync(db, ownerId, plans);
        return 0;
    }

    await using var transaction =
        await db.Database.BeginTransactionAsync();

    var createdTrips = new List<Trip>();

    foreach (var plan in pending)
    {
        var trip = new Trip
        {
            Name = plan.Name,
            Destination = plan.Destination,
            StartDate = plan.Start,
            EndDate = plan.End,
            OwnerUserId = ownerId
        };

        db.Trips.Add(trip);
        await db.SaveChangesAsync();

        var participants = plan.Participants
            .Select(name => new Participant
            {
                TripId = trip.Id,
                Name = name
            })
            .ToList();

        db.Participants.AddRange(participants);
        await db.SaveChangesAsync();

        var byName = participants.ToDictionary(item => item.Name);

        foreach (var item in plan.Expenses)
        {
            var shares = item.Shares
                .Select(share => new ExpenseShare
                {
                    ParticipantId = byName[share.Name].Id,
                    ShareAmount = share.Amount
                })
                .ToList();

            if (shares.Sum(share => share.ShareAmount) != item.Amount)
                throw new InvalidOperationException(
                    $"Частки витрати «{item.Title}» не дорівнюють сумі.");

            var expense = new Expense
            {
                TripId = trip.Id,
                Title = item.Title,
                Amount = item.Amount,
                PaidByParticipantId = byName[item.Payer].Id,
                Date = item.Date,
                Note = Marker
            };

            db.Expenses.Add(expense);
            await db.SaveChangesAsync();

            foreach (var share in shares)
                share.ExpenseId = expense.Id;

            db.ExpenseShares.AddRange(shares);
        }

        foreach (var payment in plan.Payments)
        {
            db.SettlementPayments.Add(new SettlementPayment
            {
                TripId = trip.Id,
                FromParticipantId = byName[payment.From].Id,
                ToParticipantId = byName[payment.To].Id,
                Amount = payment.Amount,
                PaidAt = payment.PaidAt,
                Note = Marker
            });
        }

        await db.SaveChangesAsync();
        createdTrips.Add(trip);
    }

    await transaction.CommitAsync();

    Console.WriteLine($"Користувач: {ownerEmail}");
    Console.WriteLine($"Додано подорожей: {createdTrips.Count}");

    foreach (var line in skipped)
        Console.WriteLine(line);

    await PrintExistingAsync(db, ownerId, plans);
    return 0;
}

static async Task<int> DeleteDemoAsync(
    AppDbContext db,
    string ownerId,
    IReadOnlyList<DemoTrip> plans)
{
    var names = plans.Select(plan => plan.Name).ToArray();
    var trips = await db.Trips
        .Where(trip =>
            trip.OwnerUserId == ownerId &&
            names.Contains(trip.Name))
        .ToListAsync();

    if (trips.Count == 0)
    {
        Console.WriteLine("Тестових подорожей для видалення немає.");
        return 0;
    }

    foreach (var trip in trips)
    {
        if (!await IsPureDemoAsync(db, trip.Id))
        {
            Console.Error.WriteLine(
                $"«{trip.Name}» містить дані поза цим набором. Видалення скасовано.");
            return 1;
        }
    }

    await using var transaction =
        await db.Database.BeginTransactionAsync();

    var tripIds = trips.Select(trip => trip.Id).ToArray();
    var payments = await db.SettlementPayments
        .Where(payment => tripIds.Contains(payment.TripId))
        .ToListAsync();

    db.SettlementPayments.RemoveRange(payments);
    db.Trips.RemoveRange(trips);
    await db.SaveChangesAsync();
    await transaction.CommitAsync();

    Console.WriteLine($"Видалено тестових подорожей: {trips.Count}.");
    return 0;
}

static async Task PrintExistingAsync(
    AppDbContext db,
    string ownerId,
    IReadOnlyList<DemoTrip> plans)
{
    var names = plans.Select(plan => plan.Name).ToArray();
    var trips = await db.Trips
        .AsNoTracking()
        .Where(trip =>
            trip.OwnerUserId == ownerId &&
            names.Contains(trip.Name))
        .OrderBy(trip => trip.StartDate)
        .ToListAsync();

    var tripIds = trips.Select(trip => trip.Id).ToArray();
    var participants = await db.Participants
        .AsNoTracking()
        .Where(item => tripIds.Contains(item.TripId))
        .ToListAsync();
    var expenses = await db.Expenses
        .AsNoTracking()
        .Where(item => tripIds.Contains(item.TripId))
        .ToListAsync();
    var expenseIds = expenses.Select(item => item.Id).ToArray();
    var shares = await db.ExpenseShares
        .AsNoTracking()
        .Where(item => expenseIds.Contains(item.ExpenseId))
        .ToListAsync();
    var payments = await db.SettlementPayments
        .AsNoTracking()
        .Where(item => tripIds.Contains(item.TripId))
        .ToListAsync();

    Console.WriteLine(
        $"Разом у наборі: подорожей {trips.Count}, учасників {participants.Count}, витрат {expenses.Count}, погашень {payments.Count}.");

    foreach (var trip in trips)
    {
        var tripParticipants = participants
            .Where(item => item.TripId == trip.Id)
            .ToList();
        var tripExpenses = expenses
            .Where(item => item.TripId == trip.Id)
            .ToList();
        var ids = tripExpenses.Select(item => item.Id).ToHashSet();
        var tripShares = shares
            .Where(item => ids.Contains(item.ExpenseId))
            .ToList();
        var tripPayments = payments
            .Where(item => item.TripId == trip.Id)
            .ToList();

        var total = tripExpenses.Sum(item => item.Amount);
        var shareTotal = tripShares.Sum(item => item.ShareAmount);
        var balances = TripLedger.BuildBalances(
            tripParticipants,
            tripExpenses,
            tripShares,
            tripPayments);
        var settlements = TripLedger.CalculateSettlements(balances);
        var debt = balances
            .Where(item => item.Balance < 0)
            .Sum(item => -item.Balance);
        var credit = balances
            .Where(item => item.Balance > 0)
            .Sum(item => item.Balance);
        var transferSum = settlements.Sum(item => item.Amount);

        Console.WriteLine();
        Console.WriteLine(
            $"{trip.Name} | {trip.Destination} | {trip.StartDate:dd.MM.yyyy}–{trip.EndDate:dd.MM.yyyy}");
        Console.WriteLine(
            $"Витрат: {tripExpenses.Count}, сума {total:0.00} грн, частки {shareTotal:0.00} грн, учасників {tripParticipants.Count}.");

        foreach (var balance in balances)
        {
            Console.WriteLine(
                $"  {balance.ParticipantName}: сплатив {balance.Paid:0.00}, частка {balance.Owed:0.00}, баланс {balance.Balance:0.00}");
        }

        foreach (var settlement in settlements)
        {
            Console.WriteLine(
                $"  переказ: {settlement.FromParticipantName} -> {settlement.ToParticipantName} {settlement.Amount:0.00}");
        }

        Console.WriteLine(
            $"  борги {debt:0.00}, вимоги {credit:0.00}, сума переказів {transferSum:0.00}, збіг {debt == credit && credit == transferSum}");
    }
}

static Task<ApplicationUser?> FindUserAsync(
    AppDbContext db,
    string email) =>
    db.Users
        .AsNoTracking()
        .FirstOrDefaultAsync(user =>
            user.NormalizedEmail == email.ToUpperInvariant());

static async Task<bool> IsPureDemoAsync(AppDbContext db, int tripId)
{
    var expenseNotes = await db.Expenses
        .Where(item => item.TripId == tripId)
        .Select(item => item.Note)
        .ToListAsync();
    var paymentNotes = await db.SettlementPayments
        .Where(item => item.TripId == tripId)
        .Select(item => item.Note)
        .ToListAsync();

    return expenseNotes.Count > 0 &&
           expenseNotes.All(note => note == Marker) &&
           paymentNotes.All(note => note == Marker);
}

static async Task<int> SeedStatisticsAsync(AppDbContext db)
{
    var trips = await db.Trips
        .OrderBy(trip => trip.Id)
        .ToListAsync();

    var ready = new List<Trip>();
    var already = new List<Trip>();

    foreach (var trip in trips)
    {
        if (IsFixtureTrip(trip.Name))
            continue;

        var notes = await db.Expenses
            .Where(expense => expense.TripId == trip.Id)
            .Select(expense => expense.Note)
            .ToListAsync();

        if (notes.Count == 0)
            ready.Add(trip);
        else if (notes.All(note => note == StatsMarker))
            already.Add(trip);
    }

    var selected = ready.Take(2).ToList();

    if (selected.Count == 0)
    {
        Console.WriteLine(
            already.Count == 0
                ? "Подорожей без витрат не знайдено. Нічого не додано."
                : "Демонстраційні витрати для статистики вже є. Нових записів не додано.");

        foreach (var trip in already)
            await PrintStatsTripAsync(db, trip);

        return 0;
    }

    await using var transaction =
        await db.Database.BeginTransactionAsync();

    for (var index = 0; index < selected.Count; index++)
    {
        var trip = selected[index];
        var names = StatsParticipantNames(index);
        var titles = StatsExpenseTitles(index);
        var participants = await db.Participants
            .Where(item => item.TripId == trip.Id)
            .ToListAsync();

        if (participants.Count == 0)
        {
            participants = names
                .Select(name => new Participant
                {
                    TripId = trip.Id,
                    Name = name
                })
                .ToList();

            db.Participants.AddRange(participants);
            await db.SaveChangesAsync();
        }

        var span = Math.Max(
            0,
            trip.EndDate.DayNumber - trip.StartDate.DayNumber);

        for (var expenseIndex = 0; expenseIndex < titles.Length; expenseIndex++)
        {
            var template = StatsExpenseTemplates()[expenseIndex];
            var amount = template.Amount;
            var payer = participants[template.PayerIndex % participants.Count];
            var date = trip.StartDate.AddDays(
                Math.Min(template.DayOffset, span));
            var shares = Equal(
                amount,
                participants.Select(item => item.Name).ToArray());

            if (shares.Sum(share => share.Amount) != amount)
                throw new InvalidOperationException(
                    $"Частки витрати «{titles[expenseIndex]}» не дорівнюють сумі.");

            var byName = participants.ToDictionary(item => item.Name);
            var expense = new Expense
            {
                TripId = trip.Id,
                Title = titles[expenseIndex],
                Amount = amount,
                PaidByParticipantId = payer.Id,
                Date = date,
                Note = StatsMarker
            };

            db.Expenses.Add(expense);
            await db.SaveChangesAsync();

            db.ExpenseShares.AddRange(shares.Select(share => new ExpenseShare
            {
                ExpenseId = expense.Id,
                ParticipantId = byName[share.Name].Id,
                ShareAmount = share.Amount
            }));
        }

        await db.SaveChangesAsync();
    }

    await transaction.CommitAsync();

    Console.WriteLine($"Додано подорожей до статистики: {selected.Count}.");

    foreach (var trip in selected)
        await PrintStatsTripAsync(db, trip);

    return 0;
}

static async Task PrintStatsTripAsync(AppDbContext db, Trip trip)
{
    var participants = await db.Participants
        .AsNoTracking()
        .Where(item => item.TripId == trip.Id)
        .OrderBy(item => item.Name)
        .ToListAsync();
    var expenses = await db.Expenses
        .AsNoTracking()
        .Where(item => item.TripId == trip.Id)
        .OrderBy(item => item.Date)
        .ThenBy(item => item.Id)
        .ToListAsync();
    var expenseIds = expenses.Select(item => item.Id).ToArray();
    var shares = await db.ExpenseShares
        .AsNoTracking()
        .Where(item => expenseIds.Contains(item.ExpenseId))
        .ToListAsync();
    var names = participants.ToDictionary(item => item.Id, item => item.Name);

    Console.WriteLine();
    Console.WriteLine(
        $"{trip.Name} | {trip.StartDate:dd.MM.yyyy}–{trip.EndDate:dd.MM.yyyy} | учасників {participants.Count}, витрат {expenses.Count}");

    foreach (var expense in expenses)
    {
        var shareTotal = shares
            .Where(share => share.ExpenseId == expense.Id)
            .Sum(share => share.ShareAmount);

        Console.WriteLine(
            $"  {expense.Date:dd.MM.yyyy} {expense.Title}: {expense.Amount:0.00} грн, сплатив {names.GetValueOrDefault(expense.PaidByParticipantId)}, частки {shareTotal:0.00}");
    }
}

static bool IsFixtureTrip(string name)
{
    if (string.IsNullOrWhiteSpace(name) || name.Trim().Length < 4)
        return true;

    string[] markers =
    [
        "Probe",
        "Spoof",
        "Hidden",
        "Cover-",
        "B-only",
        "Other-",
        "-220905"
    ];

    return markers.Any(marker =>
        name.Contains(marker, StringComparison.OrdinalIgnoreCase));
}

static string[] StatsParticipantNames(int tripIndex) =>
    tripIndex % 2 == 0
        ? ["Ірина Савчук", "Тарас Шевчук", "Наталя Бондар", "Остап Лисенко"]
        : ["Катерина Мороз", "Богдан Ткаченко", "Юлія Гнатюк", "Павло Романюк"];

static string[] StatsExpenseTitles(int tripIndex) =>
    tripIndex % 2 == 0
        ?
        [
            "Готель у Яремче",
            "Пальне до Яремче",
            "Сніданок у кафе",
            "Екскурсія на гору",
            "Продукти на вечерю",
            "Ресторан гуцульської кухні",
            "Трансфер до вокзалу"
        ]
        :
        [
            "Готель у центрі",
            "Квитки на поїзд",
            "Кава та десерти",
            "Оглядова екскурсія",
            "Продукти на пікнік",
            "Обід у ресторані",
            "Таксі до вокзалу"
        ];

static (int DayOffset, decimal Amount, int PayerIndex)[] StatsExpenseTemplates() =>
[
    (0, 4800m, 0),
    (0, 1650m, 1),
    (1, 640m, 2),
    (1, 1280m, 3),
    (2, 890m, 0),
    (2, 2360m, 1),
    (3, 420m, 2)
];

static List<DemoTrip> DemoPlans() =>
[
    new DemoTrip(
        "Вікенд у Карпатах",
        "Буковель, Україна",
        new DateOnly(2026, 11, 10),
        new DateOnly(2026, 11, 16),
        ["Марія Терналь", "Олена Коваль", "Андрій Мельник", "Софія Бойко"],
        [
            Expense("Проживання в котеджі", 7200m, "Марія Терналь", new DateOnly(2026, 11, 10),
                Equal(7200m, "Марія Терналь", "Олена Коваль", "Андрій Мельник", "Софія Бойко")),
            Expense("Пальне до Буковеля", 1850m, "Андрій Мельник", new DateOnly(2026, 11, 10),
                Equal(1850m, "Марія Терналь", "Олена Коваль", "Андрій Мельник", "Софія Бойко")),
            Expense("Продукти на тиждень", 1450m, "Олена Коваль", new DateOnly(2026, 11, 11),
                Equal(1450m, "Марія Терналь", "Олена Коваль", "Андрій Мельник", "Софія Бойко")),
            Expense("Вечеря в ресторані", 2100m, "Андрій Мельник", new DateOnly(2026, 11, 12),
                Equal(2100m, "Марія Терналь", "Олена Коваль", "Андрій Мельник", "Софія Бойко")),
            Expense("Квитки на підйомник", 1680m, "Андрій Мельник", new DateOnly(2026, 11, 13),
                Equal(1680m, "Марія Терналь", "Андрій Мельник", "Софія Бойко")),
            Expense("Кава та перекуси", 480m, "Марія Терналь", new DateOnly(2026, 11, 14),
                Equal(480m, "Марія Терналь", "Олена Коваль", "Андрій Мельник", "Софія Бойко")),
            Expense("Оренда сауни", 960m, "Олена Коваль", new DateOnly(2026, 11, 15),
            [
                Share("Марія Терналь", 400m),
                Share("Олена Коваль", 280m),
                Share("Андрій Мельник", 180m),
                Share("Софія Бойко", 100m)
            ]),
            Expense("Сувеніри", 640m, "Софія Бойко", new DateOnly(2026, 11, 16),
                Equal(640m, "Олена Коваль", "Софія Бойко"))
        ],
        []),
    new DemoTrip(
        "Літо у Львові",
        "Львів, Україна",
        new DateOnly(2026, 8, 15),
        new DateOnly(2026, 8, 19),
        ["Марія Терналь", "Олена Коваль", "Максим Петренко"],
        [
            Expense("Готель біля центру", 5400m, "Максим Петренко", new DateOnly(2026, 8, 15),
                Equal(5400m, "Марія Терналь", "Олена Коваль", "Максим Петренко")),
            Expense("Сніданки та кава", 870m, "Олена Коваль", new DateOnly(2026, 8, 16),
                Equal(870m, "Марія Терналь", "Олена Коваль", "Максим Петренко")),
            Expense("Квитки на трамвай", 186m, "Марія Терналь", new DateOnly(2026, 8, 16),
                Equal(186m, "Марія Терналь", "Олена Коваль", "Максим Петренко")),
            Expense("Екскурсія старим містом", 1260m, "Марія Терналь", new DateOnly(2026, 8, 17),
                Equal(1260m, "Марія Терналь", "Олена Коваль", "Максим Петренко")),
            Expense("Обід у кнайпі", 1530m, "Олена Коваль", new DateOnly(2026, 8, 18),
                Equal(1530m, "Марія Терналь", "Олена Коваль")),
            Expense("Дегустація шоколаду", 720m, "Максим Петренко", new DateOnly(2026, 8, 19),
            [
                Share("Максим Петренко", 300m),
                Share("Марія Терналь", 240m),
                Share("Олена Коваль", 180m)
            ])
        ],
        [
            new DemoPayment("Марія Терналь", "Максим Петренко", 1000m, new DateTimeOffset(2026, 8, 18, 18, 0, 0, TimeSpan.Zero)),
            new DemoPayment("Олена Коваль", "Максим Петренко", 500m, new DateTimeOffset(2026, 8, 19, 12, 0, 0, TimeSpan.Zero))
        ]),
    new DemoTrip(
        "Зимова подорож до Праги",
        "Прага, Чехія",
        new DateOnly(2027, 1, 15),
        new DateOnly(2027, 1, 20),
        ["Марія Терналь", "Андрій Мельник", "Софія Бойко", "Максим Петренко"],
        [
            Expense("Бронювання квартири", 9600m, "Марія Терналь", new DateOnly(2027, 1, 15),
                Equal(9600m, "Марія Терналь", "Андрій Мельник", "Софія Бойко", "Максим Петренко")),
            Expense("Квитки на потяг", 4320m, "Андрій Мельник", new DateOnly(2027, 1, 15),
                Equal(4320m, "Марія Терналь", "Андрій Мельник", "Софія Бойко", "Максим Петренко")),
            Expense("Квитки до музею", 960m, "Софія Бойко", new DateOnly(2027, 1, 16),
                Equal(960m, "Марія Терналь", "Софія Бойко", "Максим Петренко"))
        ],
        [])
];

static DemoExpense Expense(
    string title,
    decimal amount,
    string payer,
    DateOnly date,
    IReadOnlyList<DemoShare> shares) =>
    new(title, amount, payer, date, shares);

static DemoShare Share(string name, decimal amount) =>
    new(name, amount);

static IReadOnlyList<DemoShare> Equal(decimal amount, params string[] names)
{
    var totalCents = (long)decimal.Round(amount * 100m, 0, MidpointRounding.AwayFromZero);
    var baseCents = totalCents / names.Length;
    var remainder = (int)(totalCents % names.Length);
    var shares = new List<DemoShare>(names.Length);

    for (var i = 0; i < names.Length; i++)
    {
        var cents = baseCents + (i < remainder ? 1 : 0);
        shares.Add(new DemoShare(names[i], cents / 100m));
    }

    return shares;
}

sealed record DemoTrip(
    string Name,
    string Destination,
    DateOnly Start,
    DateOnly End,
    IReadOnlyList<string> Participants,
    IReadOnlyList<DemoExpense> Expenses,
    IReadOnlyList<DemoPayment> Payments);

sealed record DemoExpense(
    string Title,
    decimal Amount,
    string Payer,
    DateOnly Date,
    IReadOnlyList<DemoShare> Shares);

sealed record DemoShare(string Name, decimal Amount);

sealed record DemoPayment(
    string From,
    string To,
    decimal Amount,
    DateTimeOffset PaidAt);
