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
        }
        catch
        {
            ExpenseSummary = "—";
        }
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