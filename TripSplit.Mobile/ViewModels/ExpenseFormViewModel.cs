using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using TripSplit.Models;
using TripSplit.Services;

namespace TripSplit.ViewModels;

public class ExpenseFormViewModel : BaseViewModel
{
    private readonly TripApiService _tripApiService;

    private string _pageTitle = "Нова витрата";
    private string _saveButtonText = "Зберегти витрату";
    private string _title = string.Empty;
    private string _amountText = string.Empty;
    private Participant? _selectedPayer;
    private DateTime? _expenseDate = DateTime.Today;
    private string _note = string.Empty;
    private string _storedNote = string.Empty;
    private string _category = "Інше";
    private string _splitMode = "Порівну";
    private string _splitHint = "Сума ділиться порівну між вибраними.";

    public int TripId { get; set; }

    public int ExpenseId { get; set; }

    public bool IsEditMode =>
        ExpenseId > 0;

    public string PageTitle
    {
        get => _pageTitle;

        set => SetProperty(
            ref _pageTitle,
            value);
    }

    public string SaveButtonText
    {
        get => _saveButtonText;

        set => SetProperty(
            ref _saveButtonText,
            value);
    }

    public string Title
    {
        get => _title;

        set => SetProperty(
            ref _title,
            value);
    }

    public string AmountText
    {
        get => _amountText;

        set => SetProperty(
            ref _amountText,
            value);
    }

    public Participant? SelectedPayer
    {
        get => _selectedPayer;

        set => SetProperty(
            ref _selectedPayer,
            value);
    }

    public DateTime? ExpenseDate
    {
        get => _expenseDate;

        set => SetProperty(
            ref _expenseDate,
            value);
    }

    public string Note
    {
        get => _note;

        set => SetProperty(
            ref _note,
            value);
    }

    public IReadOnlyList<string> Categories { get; } = ExpenseCategories.All;

    public IReadOnlyList<string> SplitModes { get; } =
        ["Порівну", "Сумами", "Відсотками"];

    public string Category
    {
        get => _category;
        set => SetProperty(ref _category, value);
    }

    public string SplitMode
    {
        get => _splitMode;
        set
        {
            if (!SetProperty(ref _splitMode, value))
                return;

            SplitHint = value switch
            {
                "Сумами" => "Сума часток має точно дорівнювати витраті.",
                "Відсотками" => "Сума відсотків має бути 100%.",
                _ => "Сума ділиться порівну між вибраними."
            };
            foreach (var item in ParticipantSelections)
                item.ShowShare = value is "Сумами" or "Відсотками";
            OnPropertyChanged(nameof(IsEqualSplit));
            OnPropertyChanged(nameof(IsAmountSplit));
            OnPropertyChanged(nameof(IsPercentSplit));
        }
    }

    public bool IsEqualSplit => SplitMode == "Порівну";

    public bool IsAmountSplit => SplitMode == "Сумами";

    public bool IsPercentSplit => SplitMode == "Відсотками";

    public ICommand SetSplitModeCommand { get; }

    public string SplitHint
    {
        get => _splitHint;
        set => SetProperty(ref _splitHint, value);
    }

    public ObservableCollection<Participant> Payers { get; }
        = new();

    public ObservableCollection<ParticipantSelectionItem>
        ParticipantSelections { get; }
        = new();

    public ICommand SaveCommand { get; }

    public ExpenseFormViewModel(
        TripApiService tripApiService)
    {
        _tripApiService = tripApiService;

        SaveCommand =
            new Command(
                async () =>
                    await SaveAsync());
        SetSplitModeCommand = new Command<string>(mode =>
        {
            if (!string.IsNullOrWhiteSpace(mode))
                SplitMode = mode;
        });
    }

    public async Task LoadAsync()
    {
        if (TripId <= 0 || IsBusy)
            return;

        try
        {
            IsBusy = true;

            var participants =
                await _tripApiService
                    .GetParticipantsAsync(TripId);

            if (participants.Count == 0)
            {
                await Shell.Current.DisplayAlertAsync(
                    "Немає учасників",
                    "Спочатку додайте хоча б одного учасника подорожі.",
                    "OK");

                await Shell.Current.GoToAsync("..");

                return;
            }

            Payers.Clear();

            foreach (var participant in participants)
            {
                Payers.Add(participant);
            }

            if (IsEditMode)
            {
                await LoadExpenseAsync();
            }
            else
            {
                PrepareNewExpense();
            }
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync(
                "Помилка",
                UiErrors.ForUser(ex, "Не вдалося завантажити форму."),
                "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void PrepareNewExpense()
    {
        PageTitle =
            "Нова витрата";

        SaveButtonText =
            "Зберегти витрату";

        Title = string.Empty;
        AmountText = string.Empty;
        _storedNote = string.Empty;
        Note = string.Empty;
        Category = "Інше";
        SplitMode = "Порівну";
        ExpenseDate = DateTime.Today;

        SelectedPayer =
            Payers.FirstOrDefault();

        ParticipantSelections.Clear();

        foreach (var participant in Payers)
        {
            ParticipantSelections.Add(
                new ParticipantSelectionItem
                {
                    ParticipantId =
                        participant.Id,

                    Name =
                        participant.Name,

                    IsSelected = true,
                    ShowShare = SplitMode is "Сумами" or "Відсотками"
                });
        }
    }

    private async Task LoadExpenseAsync()
    {
        var expense =
            await _tripApiService
                .GetExpenseAsync(
                    TripId,
                    ExpenseId);

        if (expense is null)
        {
            await Shell.Current.DisplayAlertAsync(
                "Помилка",
                "Витрату не знайдено.",
                "OK");

            await Shell.Current.GoToAsync("..");

            return;
        }

        PageTitle =
            "Редагування витрати";

        SaveButtonText =
            "Зберегти зміни";

        Title =
            expense.Title;

        AmountText =
            expense.Amount.ToString(
                "0.##",
                CultureInfo.CurrentCulture);

        ExpenseDate =
            expense.Date.ToDateTime(
                TimeOnly.MinValue);

        _storedNote = expense.Note ?? string.Empty;
        Note = _storedNote.Trim() == CourseNote.Marker
            ? string.Empty
            : _storedNote;
        Category = string.IsNullOrWhiteSpace(expense.Category)
            ? "Інше"
            : expense.Category;
        SplitMode = expense.SplitMode switch
        {
            "amounts" => "Сумами",
            "percents" => "Відсотками",
            _ => "Порівну"
        };

        SelectedPayer =
            Payers.FirstOrDefault(
                participant =>
                    participant.Id ==
                    expense.PaidByParticipantId);

        var selectedIds =
            expense.Shares
                .Select(
                    share =>
                        share.ParticipantId)
                .ToHashSet();

        ParticipantSelections.Clear();

        foreach (var participant in Payers)
        {
            ParticipantSelections.Add(
                new ParticipantSelectionItem
                {
                    ParticipantId =
                        participant.Id,

                    Name =
                        participant.Name,

                    IsSelected =
                        selectedIds.Contains(
                            participant.Id),
                    ShareText = expense.Shares
                        .FirstOrDefault(share => share.ParticipantId == participant.Id) is { } share
                        ? (expense.SplitMode == "percents"
                            ? share.SharePercent?.ToString("0.##", CultureInfo.CurrentCulture)
                            : share.ShareAmount.ToString("0.##", CultureInfo.CurrentCulture)) ?? string.Empty
                        : string.Empty,
                    ShowShare = expense.SplitMode is "amounts" or "percents"
                });
        }
    }

    private async Task SaveAsync()
    {
        if (IsBusy)
            return;

        var title =
            Title?.Trim();

        if (string.IsNullOrWhiteSpace(title))
        {
            await Shell.Current.DisplayAlertAsync(
                "Помилка",
                "Введіть назву витрати.",
                "OK");

            return;
        }

        if (!TryParseAmount(
                AmountText,
                out var amount) ||
            amount <= 0)
        {
            await Shell.Current.DisplayAlertAsync(
                "Помилка",
                "Введіть коректну суму.",
                "OK");

            return;
        }

        if (SelectedPayer is null)
        {
            await Shell.Current.DisplayAlertAsync(
                "Помилка",
                "Оберіть, хто заплатив.",
                "OK");

            return;
        }

        var selected = ParticipantSelections
            .Where(participant => participant.IsSelected)
            .ToList();

        if (selected.Count == 0)
        {
            await Shell.Current.DisplayAlertAsync(
                "Помилка",
                "Оберіть хоча б одного учасника для розподілу витрати.",
                "OK");

            return;
        }

        var mode = SplitMode switch
        {
            "Сумами" => "amounts",
            "Відсотками" => "percents",
            _ => "equal"
        };
        var shares = new List<ShareRequest>();
        if (mode != "equal")
        {
            decimal running = 0;
            foreach (var participant in selected)
            {
                if (!TryParseAmount(participant.ShareText, out var share) || share <= 0)
                {
                    await Shell.Current.DisplayAlertAsync(
                        "Помилка",
                        mode == "amounts"
                            ? "Вкажіть додатну суму для кожного вибраного учасника."
                            : "Вкажіть додатний відсоток для кожного вибраного учасника.",
                        "OK");
                    return;
                }

                running += decimal.Round(share, 2);
                shares.Add(new ShareRequest
                {
                    ParticipantId = participant.ParticipantId,
                    Amount = mode == "amounts" ? decimal.Round(share, 2) : null,
                    Percent = mode == "percents" ? decimal.Round(share, 2) : null
                });
            }

            if (mode == "amounts" && decimal.Round(running, 2) != amount)
            {
                await Shell.Current.DisplayAlertAsync(
                    "Помилка",
                    $"Сума часток {running:0.00} не дорівнює витраті {amount:0.00}.",
                    "OK");
                return;
            }

            if (mode == "percents" && decimal.Round(running, 2) != 100m)
            {
                await Shell.Current.DisplayAlertAsync(
                    "Помилка",
                    $"Сума відсотків {running:0.##} має бути 100.",
                    "OK");
                return;
            }
        }

        var expenseDate =
            DateOnly.FromDateTime(
                ExpenseDate ??
                DateTime.Today);

        try
        {
            IsBusy = true;

            var trip =
                await _tripApiService
                    .GetTripAsync(TripId);

            if (trip is null)
            {
                await Shell.Current.DisplayAlertAsync(
                    "Помилка",
                    "Не вдалося знайти подорож.",
                    "OK");

                return;
            }

            if (expenseDate < trip.StartDate ||
                expenseDate > trip.EndDate)
            {
                var continueSaving =
                    await Shell.Current.DisplayAlertAsync(
                        "Дата поза межами подорожі",
                        $"Подорож триває з " +
                        $"{trip.StartDate:dd.MM.yyyy} до " +
                        $"{trip.EndDate:dd.MM.yyyy}.\n\n" +
                        $"Дата витрати: " +
                        $"{expenseDate:dd.MM.yyyy}.\n\n" +
                        "Це може бути попередня оплата " +
                        "або витрата після завершення подорожі. " +
                        "Зберегти витрату все одно?",
                        "Зберегти",
                        "Скасувати");

                if (!continueSaving)
                    return;
            }

            var request =
                new CreateExpenseRequest
                {
                    Title = title,

                    Amount = amount,

                    PaidByParticipantId =
                        SelectedPayer.Id,

                    Date = expenseDate,

                    Note = ResolveNote(),

                    Category = Category,
                    SplitMode = mode,
                    ParticipantIds =
                        selected.Select(item => item.ParticipantId).ToList(),
                    Shares = shares
                };

            if (IsEditMode)
            {
                await _tripApiService
                    .UpdateExpenseAsync(
                        TripId,
                        ExpenseId,
                        request);
            }
            else
            {
                await _tripApiService
                    .CreateExpenseAsync(
                        TripId,
                        request);
            }

            await Shell.Current
                .GoToAsync("..");
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync(
                "Помилка",
                IsEditMode
                    ? UiErrors.ForUser(ex, "Не вдалося оновити витрату.")
                    : UiErrors.ForUser(ex, "Не вдалося створити витрату."),
                "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private string ResolveNote()
    {
        var typed = Note?.Trim() ?? string.Empty;
        if (typed.Length == 0 &&
            _storedNote.Trim() == CourseNote.Marker)
            return CourseNote.Marker;

        return typed;
    }

    private static bool TryParseAmount(
        string? text,
        out decimal amount)
    {
        amount = 0;

        if (string.IsNullOrWhiteSpace(text))
            return false;

        if (decimal.TryParse(
                text,
                NumberStyles.Number,
                CultureInfo.CurrentCulture,
                out amount))
        {
            return true;
        }

        var normalized =
            text.Replace(',', '.');

        return decimal.TryParse(
            normalized,
            NumberStyles.Number,
            CultureInfo.InvariantCulture,
            out amount);
    }
}