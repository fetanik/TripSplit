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

    private string _searchText = string.Empty;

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
            OnPropertyChanged(nameof(IsAllFilter));
            RebuildVisible();
        }
    }

    public bool IsCurrentFilter => TripFilter == "current";

    public bool IsUpcomingFilter => TripFilter == "upcoming";

    public bool IsPastFilter => TripFilter == "past";

    public bool IsAllFilter => TripFilter == "all";

    public bool HasFeatured => FeaturedTrips.Count > 0;

    public bool HasNoFeatured => !HasFeatured && !IsBusy;

    public bool HasSchedule => ScheduleTrips.Count > 0;

    public bool HasNoSchedule => !HasSchedule && !IsBusy;

    public ObservableCollection<Trip> VisibleTrips { get; } = new();

    public ObservableCollection<Trip> FeaturedTrips { get; } = new();

    public ObservableCollection<Trip> ScheduleTrips { get; } = new();

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
                RebuildVisible();
        }
    }

    public string Greeting =>
        string.IsNullOrWhiteSpace(DisplayName)
            ? "Вітаємо!"
            : $"Вітаємо, {DisplayName}!";

    public string DisplayName { get; private set; } = string.Empty;

    public string Email { get; private set; } = string.Empty;

    public string Initial { get; private set; } = "?";

    public Trip? HighlightTrip { get; private set; }

    public bool HasHighlight => HighlightTrip is not null;

    public string HighlightTitle =>
        HighlightTrip?.Name ?? "Немає найближчої подорожі";

    public string HighlightMeta =>
        HighlightTrip is null
            ? "Створіть подорож, щоб побачити дати й бюджет."
            : $"{HighlightTrip.Destination} · {HighlightTrip.DateRangeText}";

    public string HighlightMoney =>
        HighlightTrip?.Budget is decimal amount
            ? $"Бюджет: {UiFormat.Money(amount)}"
            : "Бюджет не вказано";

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

    public ICommand ShowAllCommand { get; }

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
        ShowAllCommand = new Command(() => TripFilter = "all");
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
            DisplayName = await _authService.GetDisplayNameAsync() ?? string.Empty;
            Email = await _authService.GetEmailAsync() ?? string.Empty;
            Initial = UiFormat.Initial(
                string.IsNullOrWhiteSpace(DisplayName) ? Email : DisplayName);
            OnPropertyChanged(nameof(DisplayName));
            OnPropertyChanged(nameof(Email));
            OnPropertyChanged(nameof(Initial));
            OnPropertyChanged(nameof(Greeting));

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
            OnPropertyChanged(nameof(HasNoFeatured));
            OnPropertyChanged(nameof(HasNoSchedule));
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

    private bool Matches(Trip trip)
    {
        if (string.IsNullOrWhiteSpace(SearchText))
            return true;

        return trip.Name.Contains(SearchText.Trim(), StringComparison.OrdinalIgnoreCase) ||
               trip.Destination.Contains(SearchText.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    private void RebuildVisible()
    {
        var source = TripFilter switch
        {
            "upcoming" => UpcomingTrips,
            "past" => PastTrips,
            "all" => Trips,
            _ => CurrentTrips
        };

        VisibleTrips.Clear();

        foreach (var trip in source.Where(Matches))
            VisibleTrips.Add(trip);

        FeaturedTrips.Clear();
        foreach (var trip in CurrentTrips.Where(Matches)
                     .Concat(UpcomingTrips.Where(Matches))
                     .Take(3))
            FeaturedTrips.Add(trip);

        ScheduleTrips.Clear();
        foreach (var trip in CurrentTrips.Concat(UpcomingTrips).Where(Matches).Take(4))
            ScheduleTrips.Add(trip);

        HighlightTrip = CurrentTrips.FirstOrDefault(Matches)
            ?? UpcomingTrips.FirstOrDefault(Matches);
        OnPropertyChanged(nameof(HighlightTrip));
        OnPropertyChanged(nameof(HasHighlight));
        OnPropertyChanged(nameof(HighlightTitle));
        OnPropertyChanged(nameof(HighlightMeta));
        OnPropertyChanged(nameof(HighlightMoney));
        OnPropertyChanged(nameof(FeaturedTrips));
        OnPropertyChanged(nameof(HasFeatured));
        OnPropertyChanged(nameof(HasNoFeatured));
        OnPropertyChanged(nameof(HasSchedule));
        OnPropertyChanged(nameof(HasNoSchedule));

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