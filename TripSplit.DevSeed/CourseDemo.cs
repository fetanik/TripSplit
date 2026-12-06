using System.Data;
using Microsoft.EntityFrameworkCore;
using TripSplit.Api.Data;
using TripSplit.Api.DTOs;
using TripSplit.Api.Models;
using TripSplit.Api.Services;

static class CourseDemo
{
    const string Email = "olena@gmail.com";
    const string Marker = "Демонстрація курсової TripSplit 2.0";

    public static async Task<int> RunAsync(AppDbContext db)
    {
        var database = await ReadDatabaseNameAsync(db);
        Console.WriteLine($"Підключена база: {database}");
        if (!string.Equals(database, DatabaseGuard.ExpectedDatabase, StringComparison.OrdinalIgnoreCase))
        {
            Console.Error.WriteLine("Наповнення зупинено: база не tripsplit_v2.");
            return 1;
        }

        var owner = await db.Users.FirstOrDefaultAsync(user =>
            user.Email != null &&
            user.Email.ToLower() == Email);

        if (owner is null)
        {
            Console.Error.WriteLine(
                $"Користувача {Email} не знайдено. Обліковий запис не створювався, пароль не змінювався.");
            return 1;
        }

        Console.WriteLine($"Користувач: {owner.Email}, ім'я в профілі: {owner.DisplayName}");
        WriteCoverNotes();

        var today = DateOnly.FromDateTime(DateTime.Today);
        var plans = BuildPlans(today);
        var names = plans.Select(plan => plan.Name).ToArray();
        var existing = await db.Trips
            .Where(trip => trip.OwnerUserId == owner.Id && names.Contains(trip.Name))
            .ToListAsync();

        foreach (var trip in existing)
        {
            if (!await IsCourseTripAsync(db, trip.Id))
            {
                Console.Error.WriteLine(
                    $"Подорож «{trip.Name}» уже є і містить інші дані. Її не змінено.");
                return 1;
            }
        }

        var pending = plans
            .Where(plan => existing.All(trip => trip.Name != plan.Name))
            .ToList();

        if (pending.Count == 0)
        {
            Console.WriteLine("Демонстраційні подорожі вже є. Дублікати не створено.");
            await RepairAsync(db, existing, plans, today);
            await PrintAsync(db, owner.Id, names);
            return 0;
        }

        await using var transaction = await db.Database.BeginTransactionAsync();
        foreach (var plan in pending)
            await CreateAsync(db, owner.Id, plan);

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        Console.WriteLine($"Додано подорожей: {pending.Count}");
        await PrintAsync(db, owner.Id, names);
        return 0;
    }

    static async Task CreateAsync(AppDbContext db, string ownerId, Plan plan)
    {
        var trip = new Trip
        {
            Name = plan.Name,
            Destination = plan.Destination,
            StartDate = plan.Start,
            EndDate = plan.End,
            OwnerUserId = ownerId,
            Budget = plan.Budget,
            CoverImagePath = plan.Cover
        };
        db.Trips.Add(trip);
        await db.SaveChangesAsync();

        var participants = plan.People
            .Select(name => new Participant { TripId = trip.Id, Name = name })
            .ToList();
        db.Participants.AddRange(participants);
        await db.SaveChangesAsync();

        foreach (var item in plan.Expenses)
        {
            var built = BuildShares(item, participants);
            var expense = new Expense
            {
                TripId = trip.Id,
                Title = item.Title,
                Amount = item.Amount,
                PaidByParticipantId = participants[item.Payer].Id,
                Date = item.Date,
                Note = Marker,
                Category = item.Category,
                SplitMode = built.Mode
            };
            db.Expenses.Add(expense);
            await db.SaveChangesAsync();
            foreach (var share in built.Shares)
            {
                share.ExpenseId = expense.Id;
                db.ExpenseShares.Add(share);
            }
        }

        await db.SaveChangesAsync();

        var day = 0;
        for (var date = plan.Start; date <= plan.End; date = date.AddDays(1))
        {
            for (var slot = 0; slot < 2; slot++)
            {
                var template = plan.Activities[(day * 2 + slot) % plan.Activities.Length];
                var done = plan.Kind switch
                {
                    TripKind.Past => date < plan.End,
                    TripKind.Current => date < DateOnly.FromDateTime(DateTime.Today),
                    _ => false
                };
                db.TripActivities.Add(new TripActivity
                {
                    TripId = trip.Id,
                    Date = date,
                    Time = new TimeOnly(template.Hour, slot == 0 ? 0 : 30),
                    Title = template.Title,
                    Place = template.Place,
                    Category = template.Category,
                    Notes = $"{Marker}. {template.Note}",
                    EstimatedCost = template.Cost,
                    IsCompleted = done
                });
            }

            day++;
        }

        for (var index = 0; index < plan.Checklist.Count; index++)
        {
            var item = plan.Checklist[index];
            var done = plan.Kind switch
            {
                TripKind.Past => index < plan.Checklist.Count - 1,
                TripKind.Current => index < plan.Checklist.Count / 2,
                _ => index < 2
            };
            db.ChecklistItems.Add(new ChecklistItem
            {
                TripId = trip.Id,
                Title = item.Title,
                Category = item.Category,
                IsCompleted = done,
                SortOrder = index
            });
        }

        await db.SaveChangesAsync();

        if (plan.Payments == PaymentPlan.None)
            return;

        var balances = await LoadBalancesAsync(db, trip.Id);
        var settlements = TripLedger.CalculateSettlements(balances);
        if (plan.Payments == PaymentPlan.ExactCheck)
        {
            var comparison = SettlementOptimizer.Compare(balances);
            if (!comparison.ExactSearchCompleted ||
                comparison.ExactTransactionCount is null ||
                comparison.ExactTransactionCount >= comparison.GreedyTransactionCount)
            {
                throw new InvalidOperationException(
                    $"Для «{plan.Name}» точний пошук не дав менше переказів, ніж жадібний.");
            }

            Console.WriteLine(
                $"{plan.Name}: жадібний {comparison.GreedyTransactionCount}, точний {comparison.ExactTransactionCount}.");
            return;
        }

        if (plan.Payments == PaymentPlan.Partial && settlements.Count > 0)
        {
            var first = settlements[0];
            var amount = decimal.Round(first.Amount * 0.4m, 2, MidpointRounding.AwayFromZero);
            if (amount > 0)
            {
                db.SettlementPayments.Add(new SettlementPayment
                {
                    TripId = trip.Id,
                    FromParticipantId = first.FromParticipantId,
                    ToParticipantId = first.ToParticipantId,
                    Amount = amount,
                    PaidAt = DateTimeOffset.UtcNow,
                    Note = Marker
                });
            }

            return;
        }

        foreach (var settlement in settlements)
        {
            db.SettlementPayments.Add(new SettlementPayment
            {
                TripId = trip.Id,
                FromParticipantId = settlement.FromParticipantId,
                ToParticipantId = settlement.ToParticipantId,
                Amount = settlement.Amount,
                PaidAt = DateTimeOffset.UtcNow,
                Note = Marker
            });
        }
    }

    static (string Mode, List<ExpenseShare> Shares) BuildShares(
        ExpensePlan item,
        IReadOnlyList<Participant> participants)
    {
        if (item.Mode == ExpenseSplit.Equal)
        {
            var amounts = ExpenseSplit.SplitEqual(item.Amount, item.ParticipantIndexes.Length);
            return (ExpenseSplit.Equal, item.ParticipantIndexes.Select((index, order) => new ExpenseShare
            {
                ParticipantId = participants[index].Id,
                ShareAmount = amounts[order]
            }).ToList());
        }

        if (item.Mode == ExpenseSplit.Percents)
        {
            var amounts = ExpenseSplit.SplitByPercents(item.Amount, item.Percents);
            return (ExpenseSplit.Percents, item.ParticipantIndexes.Select((index, order) => new ExpenseShare
            {
                ParticipantId = participants[index].Id,
                ShareAmount = amounts[order],
                SharePercent = item.Percents[order]
            }).ToList());
        }

        if (item.Amounts.Sum() != item.Amount)
            throw new InvalidOperationException($"Суми «{item.Title}» не сходяться.");

        return (ExpenseSplit.Amounts, item.ParticipantIndexes.Select((index, order) => new ExpenseShare
        {
            ParticipantId = participants[index].Id,
            ShareAmount = item.Amounts[order]
        }).ToList());
    }

    static async Task<List<ParticipantBalanceResponse>> LoadBalancesAsync(AppDbContext db, int tripId)
    {
        var participants = await db.Participants.Where(item => item.TripId == tripId).ToListAsync();
        var expenses = await db.Expenses.Where(item => item.TripId == tripId).ToListAsync();
        var ids = expenses.Select(item => item.Id).ToList();
        var shares = await db.ExpenseShares.Where(item => ids.Contains(item.ExpenseId)).ToListAsync();
        var payments = await db.SettlementPayments.Where(item => item.TripId == tripId).ToListAsync();
        return TripLedger.BuildBalances(participants, expenses, shares, payments);
    }

    static async Task<bool> IsCourseTripAsync(AppDbContext db, int tripId)
    {
        var notes = await db.Expenses
            .Where(item => item.TripId == tripId)
            .Select(item => item.Note)
            .ToListAsync();
        return notes.Count > 0 && notes.All(note => note == Marker);
    }

    static async Task PrintAsync(AppDbContext db, string ownerId, string[] names)
    {
        var trips = await db.Trips
            .Where(trip => trip.OwnerUserId == ownerId && names.Contains(trip.Name))
            .Select(trip => trip.Id)
            .ToListAsync();
        var expenses = await db.Expenses.Where(item => trips.Contains(item.TripId)).Select(item => item.Id).ToListAsync();
        Console.WriteLine($"Подорожей: {trips.Count}");
        Console.WriteLine($"Учасників: {await db.Participants.CountAsync(item => trips.Contains(item.TripId))}");
        Console.WriteLine($"Витрат: {expenses.Count}");
        Console.WriteLine($"Часток: {await db.ExpenseShares.CountAsync(item => expenses.Contains(item.ExpenseId))}");
        Console.WriteLine($"Активностей: {await db.TripActivities.CountAsync(item => trips.Contains(item.TripId))}");
        Console.WriteLine($"Пунктів чекліста: {await db.ChecklistItems.CountAsync(item => trips.Contains(item.TripId))}");
        Console.WriteLine($"Погашень: {await db.SettlementPayments.CountAsync(item => trips.Contains(item.TripId) && item.Note == Marker)}");
        var duplicateNames = await db.Trips
            .Where(trip => trip.OwnerUserId == ownerId && names.Contains(trip.Name))
            .GroupBy(trip => trip.Name)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToListAsync();
        Console.WriteLine(duplicateNames.Count == 0
            ? "Дублікатів назв немає."
            : "Дублікати: " + string.Join(", ", duplicateNames));
    }

    static async Task<string> ReadDatabaseNameAsync(AppDbContext db)
    {
        var connection = db.Database.GetDbConnection();
        var opened = connection.State != ConnectionState.Open;
        if (opened)
            await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT current_database()";
        var value = await command.ExecuteScalarAsync();
        if (opened)
            await connection.CloseAsync();

        return value as string ?? string.Empty;
    }

    static async Task RepairAsync(
        AppDbContext db,
        IReadOnlyList<Trip> trips,
        IReadOnlyList<Plan> plans,
        DateOnly today)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var moved = 0;
        var renamed = 0;
        foreach (var trip in trips)
        {
            var plan = plans.First(item => item.Name == trip.Name);
            if (trip.CoverImagePath != plan.Cover)
                trip.CoverImagePath = plan.Cover;

            var expenses = await db.Expenses
                .Where(expense => expense.TripId == trip.Id && expense.Date > today)
                .ToListAsync();
            foreach (var expense in expenses)
            {
                expense.Date = today;
                moved++;
            }

            var participants = await db.Participants
                .Where(participant => participant.TripId == trip.Id)
                .ToListAsync();
            var hasBoyko = participants.Any(participant => participant.Name == "Андрій Бойко");
            foreach (var participant in participants.Where(participant => participant.Name == "Андрій Мороз"))
            {
                if (hasBoyko)
                {
                    Console.Error.WriteLine(
                        $"У «{trip.Name}» уже є Андрій Бойко, тому запис Андрія Мороза не змінено і дублікат не створено.");
                    continue;
                }

                participant.Name = "Андрій Бойко";
                renamed++;
                hasBoyko = true;
            }
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        var tripIds = trips.Select(trip => trip.Id).ToArray();
        var moroz = await db.Participants.CountAsync(participant =>
            tripIds.Contains(participant.TripId) && participant.Name == "Андрій Мороз");
        var boyko = await db.Participants.CountAsync(participant =>
            tripIds.Contains(participant.TripId) && participant.Name == "Андрій Бойко");
        Console.WriteLine(
            $"Оновлено обкладинки демонстраційних подорожей. Дат витрат після сьогодні перенесено: {moved}. Перейменовано учасників: {renamed}. Андрій Мороз: {moroz}. Андрій Бойко: {boyko}.");
    }

    static void WriteCoverNotes()
    {
        var solution = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", ".."));
        var uploads = Path.Combine(solution, "TripSplit.Api", "wwwroot", "uploads", "trips");
        Directory.CreateDirectory(uploads);
        var notes = Path.Combine(uploads, "course-covers.txt");
        if (!File.Exists(notes))
        {
            File.WriteAllText(
                notes,
                "Ліцензії демонстраційних обкладинок мають бути в course-covers.txt.");
        }
    }

    static List<Plan> BuildPlans(DateOnly today)
    {
        var five = new[] { "Олена Коваль", "Анна Мельник", "Софія Бондар", "Максим Шевченко", "Андрій Бойко" };
        var fourLviv = new[] { "Олена Коваль", "Анна Мельник", "Софія Бондар", "Максим Шевченко" };
        var fourRome = new[] { "Олена Коваль", "Анна Мельник", "Максим Шевченко", "Андрій Бойко" };
        var six = new[] { "Олена Коваль", "Анна Мельник", "Софія Бондар", "Максим Шевченко", "Андрій Бойко", "Марія Левченко" };
        var all = Enumerable.Range(0, 5).ToArray();
        var allSix = Enumerable.Range(0, 6).ToArray();
        var allFour = Enumerable.Range(0, 4).ToArray();

        return
        [
            new Plan(
                "Зимові Карпати",
                "Яремче та Буковель",
                today.AddDays(-2),
                today.AddDays(4),
                25000m,
                "/uploads/trips/course-carpathians.jpg",
                five,
                TripKind.Current,
                PaymentPlan.Partial,
                [
                    Expense("Котедж у Яремче", 7400m, 0, today.AddDays(-2), "Проживання", ExpenseSplit.Equal, all),
                    Expense("Квитки на Буковель", 2500m, 3, today.AddDays(-1), "Розваги", ExpenseSplit.Percents, all, percents: [30, 20, 20, 15, 15]),
                    Expense("Трансфер зі Львова", 1800m, 4, today.AddDays(-2), "Транспорт", ExpenseSplit.Equal, all),
                    Expense("Продукти на сніданки", 960m, 1, today.AddDays(-1), "Харчування", ExpenseSplit.Equal, all),
                    Expense("Вечеря в колибі", 2100m, 0, today, "Харчування", ExpenseSplit.Amounts, all, amounts: [600, 500, 400, 350, 250]),
                    Expense("Кава на схилі", 420m, 2, today, "Харчування", ExpenseSplit.Equal, all),
                    Expense("Оренда лиж", 1400m, 3, today, "Розваги", ExpenseSplit.Equal, all),
                    Expense("Аптечка та крем", 320m, 1, today.AddDays(-2), "Інше", ExpenseSplit.Equal, all),
                    Expense("Сувеніри з Буковеля", 600m, 2, today, "Покупки", ExpenseSplit.Percents, all, percents: [20, 20, 20, 20, 20])
                ],
                MountainActivities("Яремче"),
                Checklist()),
            new Plan(
                "Різдво у Львові",
                "Львів",
                today.AddDays(8),
                today.AddDays(12),
                18000m,
                "/uploads/trips/course-lviv.jpg",
                fourLviv,
                TripKind.Future,
                PaymentPlan.None,
                [
                    Expense("Квитки на потяг", 2400m, 3, today, "Транспорт", ExpenseSplit.Equal, allFour),
                    Expense("Квартира на Площі Ринок", 3600m, 0, today.AddDays(-1), "Проживання", ExpenseSplit.Equal, allFour),
                    Expense("Депозит різдвяного ярмарку", 480m, 1, today, "Харчування", ExpenseSplit.Percents, allFour, percents: [25, 25, 25, 25])
                ],
                CityActivities("Львів", "Ринок", "Оперний театр"),
                Checklist()),
            new Plan(
                "Римські канікули",
                "Рим",
                today.AddDays(45),
                today.AddDays(51),
                65000m,
                "/uploads/trips/course-rome.jpg",
                fourRome,
                TripKind.Future,
                PaymentPlan.None,
                [
                    Expense("Авіаквитки до Рима", 12000m, 3, today, "Транспорт", ExpenseSplit.Equal, allFour),
                    Expense("Депозит готелю біля Терміні", 4000m, 0, today.AddDays(-1), "Проживання", ExpenseSplit.Amounts, allFour, amounts: [1400, 1000, 800, 800]),
                    Expense("Страхування подорожі", 1600m, 1, today, "Інше", ExpenseSplit.Equal, allFour)
                ],
                CityActivities("Рим", "Колізей", "Трастевере"),
                Checklist()),
            new Plan(
                "Вікенд у Будапешті",
                "Будапешт",
                today.AddDays(18),
                today.AddDays(21),
                28000m,
                "/uploads/trips/course-budapest.jpg",
                five,
                TripKind.Future,
                PaymentPlan.None,
                [
                    Expense("Автобус до Будапешта", 3500m, 4, today, "Транспорт", ExpenseSplit.Equal, all),
                    Expense("Депозит апартаментів у Пешті", 2800m, 0, today.AddDays(-1), "Проживання", ExpenseSplit.Percents, all, percents: [20, 20, 20, 20, 20]),
                    Expense("Квитки до лазень Сечені", 900m, 2, today, "Розваги", ExpenseSplit.Equal, all)
                ],
                CityActivities("Будапешт", "Сечені", "Рибальський бастіон"),
                Checklist()),
            new Plan(
                "Літо в Хорватії",
                "Дубровник",
                today.AddDays(-36),
                today.AddDays(-29),
                85000m,
                "/uploads/trips/course-croatia.jpg",
                six,
                TripKind.Past,
                PaymentPlan.Full,
                [
                    Expense("Готель у старому місті", 28000m, 0, today.AddDays(-36), "Проживання", ExpenseSplit.Equal, allSix),
                    Expense("Авіаквитки", 18000m, 3, today.AddDays(-40), "Транспорт", ExpenseSplit.Equal, allSix),
                    Expense("Прогулянка човном", 6000m, 4, today.AddDays(-33), "Екскурсії", ExpenseSplit.Percents, allSix, percents: [20, 20, 15, 15, 15, 15]),
                    Expense("Вечері в порту", 8000m, 1, today.AddDays(-32), "Харчування", ExpenseSplit.Amounts, allSix, amounts: [1800, 1500, 1400, 1200, 1100, 1000]),
                    Expense("Продукти на сніданки", 4000m, 5, today.AddDays(-34), "Харчування", ExpenseSplit.Equal, allSix),
                    Expense("Міські стіни", 4500m, 2, today.AddDays(-31), "Екскурсії", ExpenseSplit.Equal, allSix),
                    Expense("Сувеніри з Дубровника", 1500m, 2, today.AddDays(-30), "Покупки", ExpenseSplit.Equal, allSix)
                ],
                SeaActivities(),
                Checklist()),
            new Plan(
                "Пригоди в Альпах",
                "Австрія",
                today.AddDays(-16),
                today.AddDays(-10),
                75000m,
                "/uploads/trips/course-alps.jpg",
                five,
                TripKind.Past,
                PaymentPlan.ExactCheck,
                AlpineExpenses(today),
                MountainActivities("Альпи"),
                Checklist())
        ];
    }

    static List<ExpensePlan> AlpineExpenses(DateOnly today)
    {
        var list = new List<ExpensePlan>
        {
            Expense("Гірський притулок", 7000m, 0, today.AddDays(-16), "Проживання", ExpenseSplit.Amounts, [0, 1, 2], amounts: [3000, 3000, 1000]),
            Expense("Квитки на канатку", 4000m, 3, today.AddDays(-15), "Транспорт", ExpenseSplit.Amounts, [3, 4], amounts: [2000, 2000])
        };

        (int A, int B, string Title, string Category)[] pairs =
        [
            (0, 1, "Сирний штрудель", "Харчування"),
            (3, 4, "Оренда шоломів", "Розваги"),
            (2, 0, "Карта маршрутів", "Інше"),
            (1, 3, "Обід у долині", "Харчування"),
            (4, 2, "Листівки та магніти", "Покупки"),
            (0, 3, "Екскурсія льодовиком", "Екскурсії")
        ];

        for (var index = 0; index < pairs.Length; index++)
        {
            var pair = pairs[index];
            var date = today.AddDays(-16 + index);
            list.Add(Expense(pair.Title, 6000m, pair.A, date, pair.Category, ExpenseSplit.Equal, [pair.A, pair.B]));
            list.Add(Expense(pair.Title + ", друга частка", 6000m, pair.B, date, pair.Category, ExpenseSplit.Equal, [pair.A, pair.B]));
        }

        return list;
    }

    static ExpensePlan Expense(
        string title,
        decimal amount,
        int payer,
        DateOnly date,
        string category,
        string mode,
        int[] people,
        decimal[]? amounts = null,
        decimal[]? percents = null) =>
        new(title, amount, payer, date, category, mode, people, amounts ?? [], percents ?? []);

    static ActivityPlan[] MountainActivities(string place) =>
    [
        new("Підйом на оглядовий схил", place, "Екскурсії", 400m, 9, "Зустріч біля нижньої станції."),
        new("Обід у колибі", place, "Харчування", 350m, 13, "Спільний стіл."),
        new("Прогулянка долиною", place, "Розваги", 0m, 16, "Без додаткової оплати."),
        new("Вечеря в котеджі", place, "Харчування", 300m, 19, "Готуємо разом.")
    ];

    static ActivityPlan[] CityActivities(string city, string first, string second) =>
    [
        new($"Прогулянка: {first}", city, "Екскурсії", 250m, 10, "Пішки від житла."),
        new("Кава і сніданок", city, "Харчування", 180m, 9, "Поруч із житлом."),
        new($"Огляд: {second}", city, "Екскурсії", 300m, 14, "Квитки за бажанням."),
        new("Вільний вечір", city, "Розваги", 0m, 19, "Без фіксованої програми.")
    ];

    static ActivityPlan[] SeaActivities() =>
    [
        new("Вихід у море", "Дубровник", "Екскурсії", 700m, 9, "Пірс старого порту."),
        new("Обід на набережній", "Дубровник", "Харчування", 400m, 13, "Резерв на п'ятьох."),
        new("Міські стіни", "Дубровник", "Екскурсії", 280m, 16, "Квитки в касі."),
        new("Захід сонця", "Дубровник", "Розваги", 0m, 19, "Без витрат.")
    ];

    static List<CheckPlan> Checklist() =>
    [
        new("Забронювати житло", "Бронювання"),
        new("Придбати квитки", "Транспорт"),
        new("Перевірити документи", "Документи"),
        new("Оформити страхування", "Документи"),
        new("Зібрати речі", "Речі"),
        new("Зарядити павербанк", "Речі"),
        new("Підготувати аптечку", "Речі"),
        new("Завантажити офлайн-карти", "Інше"),
        new("Узгодити маршрут", "Інше"),
        new("Перевірити бронювання", "Бронювання")
    ];

    enum TripKind { Current, Future, Past }

    enum PaymentPlan { None, Partial, Full, ExactCheck }

    sealed record Plan(
        string Name,
        string Destination,
        DateOnly Start,
        DateOnly End,
        decimal Budget,
        string Cover,
        string[] People,
        TripKind Kind,
        PaymentPlan Payments,
        IReadOnlyList<ExpensePlan> Expenses,
        ActivityPlan[] Activities,
        IReadOnlyList<CheckPlan> Checklist);

    sealed record ExpensePlan(
        string Title,
        decimal Amount,
        int Payer,
        DateOnly Date,
        string Category,
        string Mode,
        int[] ParticipantIndexes,
        decimal[] Amounts,
        decimal[] Percents);

    sealed record ActivityPlan(
        string Title,
        string Place,
        string Category,
        decimal Cost,
        int Hour,
        string Note);

    sealed record CheckPlan(string Title, string Category);
}
