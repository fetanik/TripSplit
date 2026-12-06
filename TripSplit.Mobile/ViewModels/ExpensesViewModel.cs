using System.Collections.ObjectModel;
using System.Windows.Input;
using TripSplit.Models;
using TripSplit.Services;

namespace TripSplit.ViewModels;

public class ExpensesViewModel : BaseViewModel
{
    private readonly TripApiService _tripApiService;

    public int TripId { get; set; }

    public ObservableCollection<Expense> Expenses { get; }
        = new();

    public string TotalExpensesText =>
        UiFormat.Money(
            Expenses.Sum(expense => expense.Amount));

    public string ExpenseCountText =>
        Expenses.Count.ToString();

    public string AverageExpenseText =>
        UiFormat.Money(Expenses.Count == 0
            ? 0
            : Expenses.Sum(expense => expense.Amount) / Expenses.Count);

    public ObservableCollection<string> CategoryLines { get; } = new();

    public bool HasExpenses =>
        Expenses.Count > 0;

    public bool HasNoExpenses =>
        !HasExpenses && !IsBusy;

    public ICommand AddExpenseCommand { get; }

    public ICommand EditExpenseCommand { get; }

    public ICommand DeleteExpenseCommand { get; }

    public ExpensesViewModel(
        TripApiService tripApiService)
    {
        _tripApiService = tripApiService;

        AddExpenseCommand =
            new Command(
                async () =>
                    await AddExpenseAsync());

        EditExpenseCommand =
            new Command<Expense>(
                async expense =>
                    await EditExpenseAsync(expense));

        DeleteExpenseCommand =
            new Command<Expense>(
                async expense =>
                    await DeleteExpenseAsync(expense));
    }

    public async Task LoadAsync()
    {
        if (TripId <= 0 || IsBusy)
            return;

        try
        {
            IsBusy = true;
            OnPropertyChanged(nameof(HasNoExpenses));

            var expenses =
                await _tripApiService
                    .GetExpensesAsync(TripId);

            Expenses.Clear();

            foreach (var expense in expenses)
            {
                Expenses.Add(expense);
            }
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
            CategoryLines.Clear();
            foreach (var group in Expenses
                         .GroupBy(expense => string.IsNullOrWhiteSpace(expense.Category)
                             ? "Інше"
                             : expense.Category)
                         .OrderByDescending(group => group.Sum(expense => expense.Amount)))
            {
                CategoryLines.Add(
                    $"{group.Key}: {UiFormat.Money(group.Sum(expense => expense.Amount))}");
            }

            OnPropertyChanged(nameof(TotalExpensesText));
            OnPropertyChanged(nameof(ExpenseCountText));
            OnPropertyChanged(nameof(AverageExpenseText));
            OnPropertyChanged(nameof(HasExpenses));
            OnPropertyChanged(nameof(HasNoExpenses));
        }
    }

    private async Task AddExpenseAsync()
    {
        await Shell.Current.GoToAsync(
            $"expense-form?tripId={TripId}");
    }

    private async Task EditExpenseAsync(
        Expense? expense)
    {
        if (expense is null)
            return;

        await Shell.Current.GoToAsync(
            $"expense-form?tripId={TripId}" +
            $"&expenseId={expense.Id}");
    }

    private async Task DeleteExpenseAsync(
        Expense? expense)
    {
        if (expense is null)
            return;

        var confirmed =
            await Shell.Current.DisplayAlertAsync(
                "Видалити витрату?",
                $"Ви дійсно хочете видалити " +
                $"«{expense.Title}» на суму " +
                $"{expense.Amount:F2} грн?",
                "Видалити",
                "Скасувати");

        if (!confirmed)
            return;

        try
        {
            await _tripApiService
                .DeleteExpenseAsync(
                    TripId,
                    expense.Id);

            await LoadAsync();
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync(
                "Помилка",
                UiErrors.ForUser(ex, "Не вдалося видалити витрату."),
                "OK");
        }
    }
}