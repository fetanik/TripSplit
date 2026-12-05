using TripSplit.Models;
using TripSplit.Services;

namespace TripSplit.ViewModels;

public class StatsViewModel : BaseViewModel
{
    private static readonly string[] Palette =
    [
        "#3157D5",
        "#168B67",
        "#E75B4F",
        "#7A6AD6",
        "#C4842D",
        "#10213B"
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
    private bool _hasCharts;

    public StatsViewModel(TripApiService tripApiService)
    {
        _tripApiService = tripApiService;
    }

    public IReadOnlyList<ChartSlice> TripSeries { get; private set; } = [];

    public IReadOnlyList<ChartSlice> PayerSeries { get; private set; } = [];

    public IReadOnlyList<ChartSlice> MonthSeries { get; private set; } = [];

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
            var expenses = await _tripApiService.GetOwnerExpensesAsync();
            var counts = await Task.WhenAll(
                trips.Select(async trip =>
                    (await _tripApiService.GetParticipantsAsync(trip.Id)).Count));

            var total = expenses.Sum(expense => expense.Amount);
            var seats = counts.Sum();

            TotalText = UiFormat.Money(total);
            TripCountText = trips.Count.ToString();
            ExpenseCountText = expenses.Count.ToString();
            AverageText = UiFormat.Money(
                expenses.Count == 0 ? 0 : total / expenses.Count);
            AveragePerPersonText = UiFormat.Money(
                seats == 0 ? 0 : total / seats);

            var largest = expenses
                .OrderByDescending(expense => expense.Amount)
                .FirstOrDefault();

            LargestTitle = largest?.Title ?? "Немає витрат";
            LargestMeta = largest is null
                ? string.Empty
                : $"{largest.TripName} · {largest.PaidByName}";
            LargestAmount = largest?.AmountText ?? string.Empty;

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

            HasCharts = expenses.Count > 0;
            OnPropertyChanged(nameof(TripSeries));
            OnPropertyChanged(nameof(PayerSeries));
            OnPropertyChanged(nameof(MonthSeries));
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
                ColorHex = "#3157D5"
            });
            cursor = cursor.AddMonths(1);
        }

        return points;
    }

    private static IReadOnlyList<ChartSlice> Colorize(
        IEnumerable<ChartSlice> slices)
    {
        return slices.Select((slice, index) => new ChartSlice
        {
            Label = slice.Label,
            Value = slice.Value,
            AmountText = slice.AmountText,
            ColorHex = Palette[index % Palette.Length]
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
}
