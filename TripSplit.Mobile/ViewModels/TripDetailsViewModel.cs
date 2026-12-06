using System.Collections.ObjectModel;
using System.Windows.Input;
using TripSplit.Models;
using TripSplit.Services;

namespace TripSplit.ViewModels;

public class TripDetailsViewModel : BaseViewModel
{
    private readonly TripApiService _tripApiService;

    private string _name = string.Empty;
    private string _destination = string.Empty;
    private string _dateRange = string.Empty;
    private string _statusText = string.Empty;
    private string _participantSummary = "Учасники";
    private string _expenseSummary = "—";
    private string _coverImage = "cover_mountains.jpg";
    private int _accentIndex;
    private bool _hasCustomCover;
    private bool _isUploadingCover;
    private string _perPersonText = string.Empty;
    private int _participantCount;

    public int TripId { get; set; }

    public string Name
    {
        get => _name;
        set => SetProperty(
            ref _name,
            value);
    }

    public string Destination
    {
        get => _destination;
        set => SetProperty(
            ref _destination,
            value);
    }

    public string DateRange
    {
        get => _dateRange;
        set => SetProperty(
            ref _dateRange,
            value);
    }

    public string StatusText
    {
        get => _statusText;
        set => SetProperty(
            ref _statusText,
            value);
    }

    public string ParticipantSummary
    {
        get => _participantSummary;
        set => SetProperty(
            ref _participantSummary,
            value);
    }

    public string ExpenseSummary
    {
        get => _expenseSummary;
        set => SetProperty(
            ref _expenseSummary,
            value);
    }

    public int AccentIndex
    {
        get => _accentIndex;
        set => SetProperty(
            ref _accentIndex,
            value);
    }

    public string CoverImage
    {
        get => _coverImage;
        set => SetProperty(
            ref _coverImage,
            value);
    }

    public bool HasCustomCover
    {
        get => _hasCustomCover;
        set => SetProperty(
            ref _hasCustomCover,
            value);
    }

    public string PerPersonText
    {
        get => _perPersonText;
        set => SetProperty(ref _perPersonText, value);
    }

    public bool IsUploadingCover
    {
        get => _isUploadingCover;
        set => SetProperty(
            ref _isUploadingCover,
            value);
    }

    public ObservableCollection<Participant> PreviewParticipants { get; }
        = new();

    public ObservableCollection<Expense> RecentExpenses { get; }
        = new();

    public bool HasPreviewParticipants =>
        PreviewParticipants.Count > 0;

    public bool HasRecentExpenses =>
        RecentExpenses.Count > 0;

    public ICommand OpenParticipantsCommand { get; }

    public ICommand OpenExpensesCommand { get; }

    public ICommand OpenBalancesCommand { get; }

    public ICommand OpenItineraryCommand { get; }

    public ICommand OpenChecklistCommand { get; }

    public ICommand ExportReportCommand { get; }

    public string BudgetLine { get; private set; } = "Бюджет не задано.";

    public string BudgetMessage { get; private set; } = string.Empty;

    public bool HasBudget { get; private set; }

    public double BudgetProgress { get; private set; }

    public Microsoft.Maui.Graphics.Color BudgetBarColor { get; private set; } =
        Microsoft.Maui.Graphics.Color.FromArgb("#4A914D");

    public string BudgetValueText { get; private set; } = "Не задано";

    public string SpentValueText { get; private set; } = "0,00 грн";

    public string RemainingValueText { get; private set; } = "—";

    public string UsedPercentText { get; private set; } = "0%";

    public string NextActivityText { get; private set; } = "Активностей ще немає";

    public string PrepText { get; private set; } = "Чекліст порожній";

    public double PrepProgress { get; private set; }

    public string OutstandingText { get; private set; } = "0,00 грн";

    public TripDetailsViewModel(
        TripApiService tripApiService)
    {
        _tripApiService = tripApiService;

        OpenParticipantsCommand =
            new Command(
                async () =>
                    await OpenParticipantsAsync());

        OpenExpensesCommand =
            new Command(
                async () =>
                    await OpenExpensesAsync());

        OpenBalancesCommand =
            new Command(
                async () =>
                    await OpenBalancesAsync());

        OpenItineraryCommand = new Command(async () =>
            await Shell.Current.GoToAsync($"{nameof(Views.ItineraryPage)}?tripId={TripId}"));

        OpenChecklistCommand = new Command(async () =>
            await Shell.Current.GoToAsync($"{nameof(Views.ChecklistPage)}?tripId={TripId}"));

        ExportReportCommand = new Command(async () => await ExportAsync());
    }

    public async Task LoadAsync()
    {
        if (TripId <= 0 || IsBusy)
            return;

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
                    "Подорож не знайдено.",
                    "OK");

                return;
            }

            Name =
                trip.Name;

            Destination =
                trip.Destination;

            DateRange =
                UiFormat.DateRange(
                    trip.StartDate,
                    trip.EndDate);

            StatusText = trip.StatusText;
            AccentIndex = trip.AccentIndex;
            ApplyCover(trip);

            await LoadSummaryAsync();
            await LoadBudgetAsync();
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync(
                "Помилка",
                UiErrors.ForUser(ex, "Не вдалося завантажити подорож."),
                "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadBudgetAsync()
    {
        var budget = await _tripApiService.GetBudgetAsync(TripId);
        SpentValueText = UiFormat.Money(budget?.Spent ?? 0m);
        if (budget is null || !budget.HasBudget)
        {
            HasBudget = false;
            BudgetProgress = 0;
            BudgetValueText = "Не задано";
            RemainingValueText = "—";
            UsedPercentText = "0%";
            BudgetLine = "Бюджет не задано.";
            BudgetMessage = budget?.Message ?? string.Empty;
        }
        else
        {
            HasBudget = true;
            var ratio = budget.Budget is > 0
                ? budget.Spent / budget.Budget.Value
                : 0m;
            BudgetProgress = (double)Math.Min(1m, Math.Max(0m, ratio));
            BudgetValueText = UiFormat.Money(budget.Budget ?? 0m);
            RemainingValueText = budget.Overspent
                ? $"Перевитрата {UiFormat.Money(-(budget.Remaining ?? 0m))}"
                : UiFormat.Money(budget.Remaining ?? 0m);
            UsedPercentText = $"{budget.UsedPercent:0.#}%";
            BudgetLine = RemainingValueText;
            BudgetMessage = budget.Message;
            BudgetBarColor = budget.Overspent
                ? Microsoft.Maui.Graphics.Color.FromArgb("#E75B4F")
                : budget.Warning
                    ? Microsoft.Maui.Graphics.Color.FromArgb("#F59E0B")
                    : Microsoft.Maui.Graphics.Color.FromArgb("#4A914D");
        }

        if (budget is null || !budget.HasBudget)
            BudgetBarColor = Microsoft.Maui.Graphics.Color.FromArgb("#4A914D");

        OnPropertyChanged(nameof(HasBudget));
        OnPropertyChanged(nameof(BudgetProgress));
        OnPropertyChanged(nameof(BudgetBarColor));
        OnPropertyChanged(nameof(BudgetLine));
        OnPropertyChanged(nameof(BudgetMessage));
        OnPropertyChanged(nameof(BudgetValueText));
        OnPropertyChanged(nameof(SpentValueText));
        OnPropertyChanged(nameof(RemainingValueText));
        OnPropertyChanged(nameof(UsedPercentText));
    }

    private async Task ExportAsync()
    {
        if (TripId <= 0 || IsBusy)
            return;

        try
        {
            IsBusy = true;
            var path = await _tripApiService.DownloadReportAsync(TripId);
            IsBusy = false;
            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = "Звіт TripSplit",
                File = new ShareFile(path)
            });
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync(
                "Звіт",
                UiErrors.ForUser(ex, "Не вдалося експортувати звіт."),
                "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadSummaryAsync()
    {
        try
        {
            var participants =
                await _tripApiService
                    .GetParticipantsAsync(TripId);

            PreviewParticipants.Clear();

            foreach (var participant in participants.Take(8))
                PreviewParticipants.Add(participant);

            ParticipantSummary =
                UiFormat.People(participants.Count);
            _participantCount = participants.Count;
        }
        catch
        {
            PreviewParticipants.Clear();
            ParticipantSummary = "Учасники";
        }

        OnPropertyChanged(nameof(HasPreviewParticipants));

        try
        {
            var expenses =
                await _tripApiService
                    .GetExpensesAsync(TripId);

            RecentExpenses.Clear();

            foreach (var expense in expenses
                         .OrderByDescending(item => item.Date)
                         .ThenByDescending(item => item.Id)
                         .Take(3))
            {
                RecentExpenses.Add(expense);
            }
        }
        catch
        {
            RecentExpenses.Clear();
        }

        OnPropertyChanged(nameof(HasRecentExpenses));

        try
        {
            var balances =
                await _tripApiService
                    .GetBalancesAsync(TripId);

            ExpenseSummary =
                balances is null
                    ? "—"
                    : UiFormat.Money(
                        balances.TotalExpenses);

            if (balances is not null && _participantCount > 0)
            {
                PerPersonText = UiFormat.Money(
                    decimal.Round(
                        balances.TotalExpenses / _participantCount,
                        2,
                        MidpointRounding.AwayFromZero)) + " на людину";
            }
            else
            {
                PerPersonText = string.Empty;
            }

            var owed = balances?.Balances
                .Where(item => item.Balance > 0)
                .Sum(item => item.Balance) ?? 0m;
            OutstandingText = UiFormat.Money(owed);
            OnPropertyChanged(nameof(OutstandingText));
        }
        catch
        {
            ExpenseSummary = "—";
        }

        var activities = await _tripApiService.GetActivitiesAsync(TripId);
        var next = activities.FirstOrDefault(item => !item.IsCompleted)
            ?? activities.FirstOrDefault();
        NextActivityText = next is null
            ? "Активностей ще немає"
            : $"{next.WhenText} · {next.Title}";
        OnPropertyChanged(nameof(NextActivityText));

        var checklist = await _tripApiService.GetChecklistAsync(TripId);
        var done = checklist.Count(item => item.IsCompleted);
        PrepText = checklist.Count == 0
            ? "Чекліст порожній"
            : $"{done} з {checklist.Count}";
        PrepProgress = checklist.Count == 0
            ? 0
            : (double)done / checklist.Count;
        OnPropertyChanged(nameof(PrepText));
        OnPropertyChanged(nameof(PrepProgress));
    }

    public async Task UploadCoverAsync(
        Stream content,
        string fileName,
        string? contentType)
    {
        if (TripId <= 0 || IsUploadingCover)
            return;

        try
        {
            IsUploadingCover = true;

            using var buffer = new MemoryStream();
            await content.CopyToAsync(buffer);

            if (buffer.Length == 0 ||
                buffer.Length > 5 * 1024 * 1024)
            {
                await Shell.Current.DisplayAlertAsync(
                    "Обкладинка",
                    "Оберіть зображення JPEG, PNG або WebP до 5 МБ.",
                    "OK");
                return;
            }

            buffer.Position = 0;

            var trip = await _tripApiService.UploadCoverAsync(
                TripId,
                buffer,
                fileName,
                contentType);

            if (trip is not null)
                ApplyCover(trip);
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync(
                "Обкладинка",
                UiErrors.ForUser(ex, "Не вдалося оновити обкладинку."),
                "OK");
        }
        finally
        {
            IsUploadingCover = false;
        }
    }

    public async Task ResetCoverAsync()
    {
        if (TripId <= 0 || IsUploadingCover)
            return;

        try
        {
            IsUploadingCover = true;

            var trip =
                await _tripApiService.DeleteCoverAsync(TripId);

            if (trip is not null)
                ApplyCover(trip);
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync(
                "Обкладинка",
                UiErrors.ForUser(ex, "Не вдалося оновити обкладинку."),
                "OK");
        }
        finally
        {
            IsUploadingCover = false;
        }
    }

    private void ApplyCover(Trip trip)
    {
        CoverImage = trip.CoverImage;
        HasCustomCover =
            !string.IsNullOrWhiteSpace(trip.CoverImagePath);
    }

    private async Task OpenParticipantsAsync()
    {
        if (TripId <= 0)
            return;

        await Shell.Current.GoToAsync(
            $"{nameof(Views.ParticipantsPage)}?tripId={TripId}");
    }

    private async Task OpenExpensesAsync()
    {
        if (TripId <= 0)
            return;

        await Shell.Current.GoToAsync(
            $"{nameof(Views.ExpensesPage)}?tripId={TripId}");
    }

    private async Task OpenBalancesAsync()
    {
        if (TripId <= 0)
            return;

        await Shell.Current.GoToAsync(
            $"balances?tripId={TripId}");
    }
}