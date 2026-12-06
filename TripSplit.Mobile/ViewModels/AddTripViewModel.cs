using System.Windows.Input;
using TripSplit.Models;
using TripSplit.Services;

namespace TripSplit.ViewModels;

public class AddTripViewModel : BaseViewModel
{
    private readonly TripApiService _tripApiService;

    private int _tripId;
    private string _name = string.Empty;
    private string _destination = string.Empty;
    private DateTime? _startDate = DateTime.Today;
    private DateTime? _endDate = DateTime.Today.AddDays(1);

    public int TripId => _tripId;

    public bool IsEdit => _tripId > 0;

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

    public DateTime? StartDate
    {
        get => _startDate;
        set => SetProperty(
            ref _startDate,
            value);
    }

    public DateTime? EndDate
    {
        get => _endDate;
        set => SetProperty(ref _endDate, value);
    }

    private string _budgetText = string.Empty;

    public string BudgetText
    {
        get => _budgetText;
        set => SetProperty(ref _budgetText, value);
    }

    public ICommand SaveCommand { get; }

    public AddTripViewModel(
        TripApiService tripApiService)
    {
        _tripApiService = tripApiService;

        SaveCommand =
            new Command(
                async () =>
                    await SaveAsync());
    }

    public async Task LoadAsync(int tripId)
    {
        if (tripId <= 0 || IsBusy)
            return;

        try
        {
            IsBusy = true;
            _tripId = tripId;

            var trip = await _tripApiService.GetTripAsync(tripId);

            if (trip is null)
            {
                await Shell.Current.DisplayAlertAsync(
                    "Помилка",
                    "Подорож не знайдено.",
                    "OK");
                return;
            }

            Name = trip.Name;
            Destination = trip.Destination;
            StartDate = trip.StartDate.ToDateTime(TimeOnly.MinValue);
            EndDate = trip.EndDate.ToDateTime(TimeOnly.MinValue);
            BudgetText = trip.Budget?.ToString("0.##", System.Globalization.CultureInfo.CurrentCulture) ?? string.Empty;
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync(
                "Помилка",
                UiErrors.ForUser(ex, "Не вдалося відкрити подорож."),
                "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task SaveAsync()
    {
        if (IsBusy)
            return;

        var name =
            Name?.Trim();

        var destination =
            Destination?.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            await Shell.Current.DisplayAlertAsync(
                "Помилка",
                "Введіть назву подорожі.",
                "OK");

            return;
        }

        if (string.IsNullOrWhiteSpace(destination))
        {
            await Shell.Current.DisplayAlertAsync(
                "Помилка",
                "Введіть місце призначення.",
                "OK");

            return;
        }

        var startDate =
            StartDate ?? DateTime.Today;

        var endDate =
            EndDate ?? startDate.AddDays(1);

        if (endDate < startDate)
        {
            await Shell.Current.DisplayAlertAsync(
                "Помилка",
                "Дата завершення не може бути раніше дати початку.",
                "OK");

            return;
        }

        decimal? budget = null;
        if (!string.IsNullOrWhiteSpace(BudgetText))
        {
            if (!decimal.TryParse(
                    BudgetText.Replace(',', '.'),
                    System.Globalization.NumberStyles.Number,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out var parsed) ||
                parsed < 0)
            {
                await Shell.Current.DisplayAlertAsync(
                    "Помилка",
                    "Бюджет має бути невід'ємною сумою або порожнім.",
                    "OK");
                return;
            }

            budget = decimal.Round(parsed, 2);
        }

        try
        {
            IsBusy = true;

            var trip =
                new Trip
                {
                    Id = _tripId,
                    Name = name,
                    Destination = destination,
                    StartDate = DateOnly.FromDateTime(startDate),
                    EndDate = DateOnly.FromDateTime(endDate),
                    Budget = budget
                };

            if (IsEdit)
                await _tripApiService.UpdateTripAsync(trip);
            else
                await _tripApiService.CreateTripAsync(trip);

            await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync(
                "Помилка",
                UiErrors.ForUser(
                    ex,
                    IsEdit
                        ? "Не вдалося зберегти подорож."
                        : "Не вдалося створити подорож."),
                "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }
}