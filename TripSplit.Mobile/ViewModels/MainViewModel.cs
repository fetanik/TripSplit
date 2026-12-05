using System.Collections.ObjectModel;
using System.Windows.Input;
using TripSplit.Models;
using TripSplit.Services;
using TripSplit.Views;

namespace TripSplit.ViewModels;

public class MainViewModel : BaseViewModel
{
    private readonly TripApiService _tripApiService;

    private readonly AuthService _authService;

    private readonly AppNavigationService
        _navigationService;

    private Trip? _selectedTrip;

    public ObservableCollection<Trip> Trips { get; }
        = new();

    public ObservableCollection<Trip> CurrentTrips { get; }
        = new();

    public ObservableCollection<Trip> UpcomingTrips { get; }
        = new();

    public ObservableCollection<Trip> PastTrips { get; }
        = new();

    private bool _hasTrips;

    public bool HasTrips
    {
        get => _hasTrips;

        private set
        {
            if (SetProperty(ref _hasTrips, value))
            {
                OnPropertyChanged(nameof(HasNoTrips));
            }
        }
    }

    public bool HasNoTrips =>
        !HasTrips && !IsBusy;

    public bool ShowEmptyList =>
        !IsBusy && VisibleTrips.Count == 0;

    public string EmptyListText =>
        HasTrips
            ? "У цій групі ще немає подорожей."
            : "У вас ще немає подорожей.";

    public bool HasCurrentTrips =>
        CurrentTrips.Count > 0;

    public bool HasUpcomingTrips =>
        UpcomingTrips.Count > 0;

    public bool HasPastTrips =>
        PastTrips.Count > 0;

    public string TripCountText =>
        UiFormat.Trips(Trips.Count);

    private string _tripFilter = "current";

    public string TripFilter
    {
        get => _tripFilter;
        set
        {
            if (!SetProperty(ref _tripFilter, value))
                return;

            OnPropertyChanged(nameof(IsCurrentFilter));
            OnPropertyChanged(nameof(IsUpcomingFilter));
            OnPropertyChanged(nameof(IsPastFilter));
            RebuildVisible();
        }
    }

    public bool IsCurrentFilter => TripFilter == "current";

    public bool IsUpcomingFilter => TripFilter == "upcoming";

    public bool IsPastFilter => TripFilter == "past";

    public ObservableCollection<Trip> VisibleTrips { get; } = new();

    public bool HasVisibleTrips => VisibleTrips.Count > 0;

    public string CurrentCount => CurrentTrips.Count.ToString();

    public string UpcomingCount => UpcomingTrips.Count.ToString();

    public string PastCount => PastTrips.Count.ToString();

    public bool HasNextTrip => UpcomingTrips.Count > 0;

    public string NextTripLine
    {
        get
        {
            var next = UpcomingTrips.FirstOrDefault();
            return next is null
                ? string.Empty
                : $"{next.Name} · {UiFormat.Date(next.StartDate)}";
        }
    }

    public ICommand ShowCurrentCommand { get; }

    public ICommand ShowUpcomingCommand { get; }

    public ICommand ShowPastCommand { get; }

    public Trip? SelectedTrip
    {
        get => _selectedTrip;

        set
        {
            if (!SetProperty(
                    ref _selectedTrip,
                    value))
            {
                return;
            }

            if (value is not null)
            {
                OpenTripCommand.Execute(value);
            }
        }
    }

    public ICommand LoadTripsCommand { get; }

    public ICommand AddTripCommand { get; }

    public ICommand OpenTripCommand { get; }

    public ICommand LogoutCommand { get; }

    public MainViewModel(
        TripApiService tripApiService,
        AuthService authService,
        AppNavigationService navigationService)
    {
        _tripApiService =
            tripApiService;

        _authService =
            authService;

        _navigationService =
            navigationService;

        LoadTripsCommand =
            new Command(
                async () =>
                    await LoadTripsAsync());

        AddTripCommand =
            new Command(
                async () =>
                    await AddTripAsync());

        OpenTripCommand =
            new Command<Trip>(
                async trip =>
                    await OpenTripAsync(trip));

        LogoutCommand =
            new Command(
                async () =>
                    await LogoutAsync());

        ShowCurrentCommand = new Command(() => TripFilter = "current");
        ShowUpcomingCommand = new Command(() => TripFilter = "upcoming");
        ShowPastCommand = new Command(() => TripFilter = "past");
    }

    private async Task LoadTripsAsync()
    {
        if (IsBusy)
            return;

        try
        {
            IsBusy = true;
            OnPropertyChanged(nameof(HasNoTrips));
            OnPropertyChanged(nameof(ShowEmptyList));

            var trips =
                await _tripApiService
                    .GetTripsAsync();

            Trips.Clear();

            foreach (var trip in trips)
            {
                Trips.Add(trip);
            }

            RebuildGroups();
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync(
                "Помилка",
                UiErrors.ForUser(ex, "Не вдалося завантажити подорожі."),
                "OK");
        }
        finally
        {
            IsBusy = false;
            HasTrips = Trips.Count > 0;
            OnPropertyChanged(nameof(HasNoTrips));
            OnPropertyChanged(nameof(ShowEmptyList));
            OnPropertyChanged(nameof(EmptyListText));
        }
    }

    private void RebuildGroups()
    {
        var today =
            DateOnly.FromDateTime(DateTime.Today);

        CurrentTrips.Clear();
        UpcomingTrips.Clear();
        PastTrips.Clear();

        foreach (var trip in Trips.OrderBy(trip => trip.StartDate))
        {
            if (today < trip.StartDate)
                UpcomingTrips.Add(trip);
            else if (today > trip.EndDate)
                PastTrips.Add(trip);
            else
                CurrentTrips.Add(trip);
        }

        var past =
            PastTrips
                .OrderByDescending(trip => trip.EndDate)
                .ToList();

        PastTrips.Clear();

        foreach (var trip in past)
            PastTrips.Add(trip);

        OnPropertyChanged(nameof(HasCurrentTrips));
        OnPropertyChanged(nameof(HasUpcomingTrips));
        OnPropertyChanged(nameof(HasPastTrips));
        OnPropertyChanged(nameof(TripCountText));
        OnPropertyChanged(nameof(CurrentCount));
        OnPropertyChanged(nameof(UpcomingCount));
        OnPropertyChanged(nameof(PastCount));
        OnPropertyChanged(nameof(HasNextTrip));
        OnPropertyChanged(nameof(NextTripLine));
        RebuildVisible();
    }

    private void RebuildVisible()
    {
        var source = TripFilter switch
        {
            "upcoming" => UpcomingTrips,
            "past" => PastTrips,
            _ => CurrentTrips
        };

        VisibleTrips.Clear();

        foreach (var trip in source)
            VisibleTrips.Add(trip);

        OnPropertyChanged(nameof(HasVisibleTrips));
        OnPropertyChanged(nameof(ShowEmptyList));
        OnPropertyChanged(nameof(EmptyListText));
    }

    private async Task AddTripAsync()
    {
        await Shell.Current.GoToAsync(
            nameof(AddTripPage));
    }

    private async Task OpenTripAsync(
        Trip? trip)
    {
        if (trip is null)
            return;

        SelectedTrip = null;

        await Shell.Current.GoToAsync(
            $"{nameof(TripDetailsPage)}?tripId={trip.Id}");
    }

    private async Task LogoutAsync()
    {
        var confirmed =
            await Shell.Current.DisplayAlertAsync(
                "Вийти з акаунта?",
                "Ви дійсно хочете вийти?",
                "Вийти",
                "Скасувати");

        if (!confirmed)
            return;

        await _authService.LogoutAsync();

        Trips.Clear();
        RebuildGroups();
        HasTrips = false;

        _navigationService.ShowLogin();
    }
}