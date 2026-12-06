using System.Collections.ObjectModel;
using System.Globalization;
using TripSplit.Models;
using TripSplit.Services;

namespace TripSplit.ViewModels;

public class StatsViewModel : BaseViewModel
{
    private static readonly string[] Palette =
    [
        "#4A914D",
        "#32733B",
        "#849A53",
        "#168B67",
        "#E75B4F",
        "#8A9386"
    ];

    private static readonly string[] CategoryPalette =
    [
        "#4A914D",
        "#2F6F9F",
        "#C4841D",
        "#849A53",
        "#7A4E8A",
        "#168B67",
        "#E07A5F"
    ];

    private readonly TripApiService _tripApiService;

    private string _totalText = "0,00 грн";
    private string _tripCountText = "0";
    private string _expenseCountText = "0";
    private string _averageText = "0,00 грн";
    private string _averagePerPersonText = "0,00 грн";
    private string _largestTitle = "Немає витрат";
    private string _largestMeta = string.Empty;
    private string _largestAmount = string.Empty;
    private string _mostExpensiveTrip = "Немає подорожей";
    private string _mostExpensiveTripAmount = string.Empty;
    private string _topPayer = "Немає оплат";
    private string _topPayerAmount = string.Empty;
    private string _budgetText = "0,00 грн";
    private string _dayPeriodText = string.Empty;
    private string _outstandingText = "0,00 грн";
    private string _repaidText = "0,00 грн";
    private string _selectedCategory = "Усі категорії";
    private TripChoice? _selectedTrip;
    private bool _hasCharts;
    private bool _hasSummary;
    private bool _suppress;

    public StatsViewModel(TripApiService tripApiService)
    {
        _tripApiService = tripApiService;
    }

    public IReadOnlyList<ChartSlice> TripSeries { get; private set; } = [];

    public IReadOnlyList<ChartSlice> PayerSeries { get; private set; } = [];

    public IReadOnlyList<ChartSlice> MonthSeries { get; private set; } = [];

    public IReadOnlyList<ChartSlice> CategorySeries { get; private set; } = [];

    public IReadOnlyList<ChartSlice> DaySeries { get; private set; } = [];

    public ObservableCollection<TripChoice> TripChoices { get; } = new();

    public IReadOnlyList<string> CategoryChoices { get; } =
        ["Усі категорії", ..ExpenseCategories.All];

    public TripChoice? SelectedTrip
    {
        get => _selectedTrip;
        set
        {
            if (SetProperty(ref _selectedTrip, value) && !_suppress)
                _ = LoadAsync();
        }
    }

    public string SelectedCategory
    {
        get => _selectedCategory;
        set
        {
            if (SetProperty(ref _selectedCategory, value) && !_suppress)
                _ = LoadAsync();
        }
    }

    public string TotalText
    {
        get => _totalText;
        set => SetProperty(ref _totalText, value);
    }

    public string TripCountText
    {
        get => _tripCountText;
        set => SetProperty(ref _tripCountText, value);
    }

    public string ExpenseCountText
    {
        get => _expenseCountText;
        set => SetProperty(ref _expenseCountText, value);
    }

    public string AverageText
    {
        get => _averageText;
        set => SetProperty(ref _averageText, value);
    }

    public string AveragePerPersonText
    {
        get => _averagePerPersonText;
        set => SetProperty(ref _averagePerPersonText, value);
    }

    public string LargestTitle
    {
        get => _largestTitle;
        set => SetProperty(ref _largestTitle, value);
    }

    public string LargestMeta
    {
        get => _largestMeta;
        set => SetProperty(ref _largestMeta, value);
    }

    public string LargestAmount
    {
        get => _largestAmount;
        set => SetProperty(ref _largestAmount, value);
    }

    public string MostExpensiveTrip
    {
        get => _mostExpensiveTrip;
        set => SetProperty(ref _mostExpensiveTrip, value);
    }

    public string MostExpensiveTripAmount
    {
        get => _mostExpensiveTripAmount;
        set => SetProperty(ref _mostExpensiveTripAmount, value);
    }

    public string TopPayer
    {
        get => _topPayer;
        set => SetProperty(ref _topPayer, value);
    }

    public string TopPayerAmount
    {
        get => _topPayerAmount;
        set => SetProperty(ref _topPayerAmount, value);
    }

    public bool HasCharts
    {
        get => _hasCharts;
        set => SetProperty(ref _hasCharts, value);
    }

    public bool HasSummary
    {
        get => _hasSummary;
        set => SetProperty(ref _hasSummary, value);
    }

    public string DayPeriodText
    {
        get => _dayPeriodText;
        set => SetProperty(ref _dayPeriodText, value);
    }

    public string BudgetText
    {
        get => _budgetText;
        set => SetProperty(ref _budgetText, value);
    }

    public string OutstandingText
    {
        get => _outstandingText;
        set => SetProperty(ref _outstandingText, value);
    }

    public string RepaidText
    {
        get => _repaidText;
        set => SetProperty(ref _repaidText, value);
    }

    public bool HasNoCharts =>
        !HasCharts && !IsBusy;

    public async Task LoadAsync()
    {
        if (IsBusy)
            return;

        try
        {
            IsBusy = true;
            OnPropertyChanged(nameof(HasNoCharts));

            var trips = await _tripApiService.GetTripsAsync();
            EnsureChoices(trips);
            var tripId = SelectedTrip?.Id;
            var category = SelectedCategory == "Усі категорії"
                ? null
                : SelectedCategory;
            var expenses = (await _tripApiService.GetOwnerExpensesAsync())
                .Where(expense => tripId is null || expense.TripId == tripId)
                .Where(expense =>
                    category is null ||
                    string.Equals(expense.Category, category, StringComparison.Ordinal))
                .ToList();
            var stats = await _tripApiService.GetStatsAsync(tripId, category);

            var total = stats.TotalSpent;

            TotalText = UiFormat.Money(total);
            TripCountText = trips.Count.ToString();
            ExpenseCountText = expenses.Count.ToString();
            AverageText = UiFormat.Money(
                expenses.Count == 0 ? 0 : total / expenses.Count);
            AveragePerPersonText = UiFormat.Money(stats.AveragePerParticipant);
            BudgetText = UiFormat.Money(stats.TotalBudget);
            OutstandingText = UiFormat.Money(stats.OutstandingDebt);
            RepaidText = UiFormat.Money(stats.Repaid);

            var largest = expenses
                .OrderByDescending(expense => expense.Amount)
                .FirstOrDefault();

            LargestTitle = string.IsNullOrWhiteSpace(stats.LargestExpenseTitle)
                ? "Немає витрат"
                : stats.LargestExpenseTitle;
            LargestMeta = largest is null
                ? string.Empty
                : $"{largest.TripName} · {largest.PaidByName}";
            LargestAmount = stats.LargestExpense == 0
                ? string.Empty
                : UiFormat.Money(stats.LargestExpense);

            var tripTotals = trips
                .Select(trip => new
                {
                    trip.Name,
                    Amount = expenses
                        .Where(expense => expense.TripId == trip.Id)
                        .Sum(expense => expense.Amount)
                })
                .Where(item => item.Amount > 0)
                .OrderByDescending(item => item.Amount)
                .ToList();

            var richest = tripTotals.FirstOrDefault();
            MostExpensiveTrip = richest?.Name ?? "Немає подорожей";
            MostExpensiveTripAmount = richest is null
                ? string.Empty
                : UiFormat.Money(richest.Amount);

            var payers = expenses
                .GroupBy(expense => expense.PaidByName)
                .Select(group => new
                {
                    Name = group.Key,
                    Amount = group.Sum(expense => expense.Amount)
                })
                .OrderByDescending(item => item.Amount)
                .ToList();

            var top = payers.FirstOrDefault();
            TopPayer = string.IsNullOrWhiteSpace(top?.Name)
                ? "Немає оплат"
                : top!.Name;
            TopPayerAmount = top is null
                ? string.Empty
                : UiFormat.Money(top.Amount);

            TripSeries = Colorize(tripTotals.Select(item =>
                new ChartSlice
                {
                    Label = item.Name,
                    Value = item.Amount,
                    AmountText = UiFormat.Money(item.Amount)
                }));
            PayerSeries = Colorize(payers.Select(item =>
                new ChartSlice
                {
                    Label = item.Name,
                    Value = item.Amount,
                    AmountText = UiFormat.Money(item.Amount)
                }));
            MonthSeries = BuildMonths(expenses);
            CategorySeries = Colorize(stats.ByCategory.Select(item =>
                new ChartSlice
                {
                    Label = item.Name,
                    Value = item.Amount,
                    AmountText = UiFormat.Money(item.Amount)
                }), CategoryPalette);
            DaySeries = BuildDays(stats.ByDay);

            HasCharts = expenses.Count > 0;
            HasSummary = true;
            OnPropertyChanged(nameof(TripSeries));
            OnPropertyChanged(nameof(PayerSeries));
            OnPropertyChanged(nameof(MonthSeries));
            OnPropertyChanged(nameof(CategorySeries));
            OnPropertyChanged(nameof(DaySeries));
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync(
                "Помилка",
                UiErrors.ForUser(ex, "Не вдалося завантажити статистику."),
                "OK");
        }
        finally
        {
            IsBusy = false;
            OnPropertyChanged(nameof(HasNoCharts));
        }
    }

    private static IReadOnlyList<ChartSlice> BuildMonths(
        IReadOnlyList<OwnerExpense> expenses)
    {
        if (expenses.Count == 0)
            return [];

        var buckets = expenses
            .GroupBy(expense => new DateOnly(
                expense.Date.Year,
                expense.Date.Month,
                1))
            .ToDictionary(
                group => group.Key,
                group => group.Sum(expense => expense.Amount));

        var cursor = buckets.Keys.Min();
        var end = buckets.Keys.Max();
        var points = new List<ChartSlice>();

        while (cursor <= end)
        {
            var amount = buckets.GetValueOrDefault(cursor);
            points.Add(new ChartSlice
            {
                Label = MonthLabel(cursor),
                Value = amount,
                AmountText = UiFormat.Money(amount),
                ColorHex = "#4A914D"
            });
            cursor = cursor.AddMonths(1);
        }

        return points;
    }

    private IReadOnlyList<ChartSlice> BuildDays(IReadOnlyList<NamedAmount> days)
    {
        var parsed = days.Select(item =>
        {
            var ok = DateOnly.TryParseExact(
                item.Name,
                "dd.MM.yyyy",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var date);
            return new ChartSlice
            {
                Label = ok ? date.ToString("dd.MM") : item.Name,
                Value = item.Amount,
                AmountText = UiFormat.Money(item.Amount),
                ColorHex = "#4A914D",
                SortDate = ok ? date : null
            };
        }).OrderBy(item => item.SortDate ?? DateOnly.MaxValue)
          .ThenBy(item => item.Label)
          .ToList();

        var dated = parsed.Where(item => item.SortDate is not null).Select(item => item.SortDate!.Value).ToList();
        DayPeriodText = dated.Count == 0
            ? string.Empty
            : dated[0].Year == dated[^1].Year
                ? $"Період: {dated[0]:dd.MM.yyyy} — {dated[^1]:dd.MM.yyyy}"
                : $"Період: {dated[0]:dd.MM.yyyy} — {dated[^1]:dd.MM.yyyy}";
        return parsed;
    }

    private static IReadOnlyList<ChartSlice> Colorize(
        IEnumerable<ChartSlice> slices,
        string[]? palette = null)
    {
        var colors = palette ?? Palette;
        return slices.Select((slice, index) => new ChartSlice
        {
            Label = slice.Label,
            Value = slice.Value,
            AmountText = slice.AmountText,
            ColorHex = colors[index % colors.Length],
            SortDate = slice.SortDate
        }).ToList();
    }

    private static string MonthLabel(DateOnly month)
    {
        var name = month.Month switch
        {
            1 => "січ",
            2 => "лют",
            3 => "бер",
            4 => "кві",
            5 => "тра",
            6 => "чер",
            7 => "лип",
            8 => "сер",
            9 => "вер",
            10 => "жов",
            11 => "лис",
            _ => "гру"
        };

        return $"{name} {month:yy}";
    }

    private void EnsureChoices(IReadOnlyList<Trip> trips)
    {
        var selectedId = SelectedTrip?.Id;
        _suppress = true;
        TripChoices.Clear();
        TripChoices.Add(new TripChoice(null, "Усі подорожі"));
        foreach (var trip in trips.OrderBy(item => item.Name))
            TripChoices.Add(new TripChoice(trip.Id, trip.Name));

        SelectedTrip = TripChoices.FirstOrDefault(item => item.Id == selectedId)
            ?? TripChoices[0];
        if (string.IsNullOrWhiteSpace(SelectedCategory))
            SelectedCategory = CategoryChoices[0];
        _suppress = false;
    }
}

public class TripChoice
{
    public TripChoice(int? id, string label)
    {
        Id = id;
        Label = label;
    }

    public int? Id { get; }

    public string Label { get; }
}
