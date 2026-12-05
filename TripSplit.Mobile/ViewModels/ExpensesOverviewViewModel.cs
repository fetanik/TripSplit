using System.Collections.ObjectModel;
using System.Windows.Input;
using TripSplit.Models;
using TripSplit.Services;

namespace TripSplit.ViewModels;

public class ExpensesOverviewViewModel : BaseViewModel
{
    private readonly TripApiService _tripApiService;
    private readonly List<OwnerExpense> _allExpenses = new();

    private string _totalText = "0,00 грн";
    private string _countText = "0";
    private TripExpenseFilter? _selectedTripFilter;

    public ObservableCollection<OwnerExpense> Expenses { get; }
        = new();

    public ObservableCollection<TripExpenseFilter> TripFilters { get; }
        = new();

    public TripExpenseFilter? SelectedTripFilter
    {
        get => _selectedTripFilter;
        set
        {
            if (SetProperty(ref _selectedTripFilter, value))
                ApplyFilter();
        }
    }

    public string TotalText
    {
        get => _totalText;
        set => SetProperty(ref _totalText, value);
    }

    public string CountText
    {
        get => _countText;
        set => SetProperty(ref _countText, value);
    }

    public bool HasExpenses =>
        Expenses.Count > 0;

    public bool HasNoExpenses =>
        !HasExpenses && !IsBusy;

    public ICommand OpenExpenseCommand { get; }

    public ExpensesOverviewViewModel(
        TripApiService tripApiService)
    {
        _tripApiService = tripApiService;

        OpenExpenseCommand = new Command<OwnerExpense>(
            async expense =>
            {
                if (expense is null)
                    return;

                await Shell.Current.GoToAsync(
                    $"expense-form?tripId={expense.TripId}&expenseId={expense.Id}");
            });
    }

    public async Task LoadAsync()
    {
        if (IsBusy)
            return;

        try
        {
            IsBusy = true;
            OnPropertyChanged(nameof(HasNoExpenses));

            var expenses =
                await _tripApiService.GetOwnerExpensesAsync();

            List<Trip> trips;

            try
            {
                trips = await _tripApiService.GetTripsAsync();
            }
            catch
            {
                trips = expenses
                    .GroupBy(expense => expense.TripId)
                    .Select(group => new Trip
                    {
                        Id = group.Key,
                        Name = group.First().TripName
                    })
                    .ToList();
            }

            _allExpenses.Clear();
            _allExpenses.AddRange(expenses);

            var previousTripId = SelectedTripFilter?.TripId;

            TripFilters.Clear();
            TripFilters.Add(
                new TripExpenseFilter(null, "Усі подорожі"));

            foreach (var trip in trips.OrderBy(trip => trip.Name))
            {
                TripFilters.Add(
                    new TripExpenseFilter(trip.Id, trip.Name));
            }

            SelectedTripFilter =
                TripFilters.FirstOrDefault(filter =>
                    filter.TripId == previousTripId)
                ?? TripFilters[0];
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync(
                "Помилка",
                UiErrors.ForUser(ex, "Не вдалося завантажити витрати."),
                "OK");
        }
        finally
        {
            IsBusy = false;
            ApplyFilter();
        }
    }

    private void ApplyFilter()
    {
        var tripId = SelectedTripFilter?.TripId;

        var visible = tripId is null
            ? _allExpenses
            : _allExpenses
                .Where(expense => expense.TripId == tripId)
                .ToList();

        Expenses.Clear();

        foreach (var expense in visible)
            Expenses.Add(expense);

        TotalText = UiFormat.Money(
            visible.Sum(expense => expense.Amount));

        CountText = visible.Count.ToString();

        OnPropertyChanged(nameof(HasExpenses));
        OnPropertyChanged(nameof(HasNoExpenses));
    }
}
