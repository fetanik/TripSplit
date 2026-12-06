using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using TripSplit.Models;
using TripSplit.Services;

namespace TripSplit.ViewModels;

public class ItineraryViewModel : BaseViewModel
{
    private readonly TripApiService _api;
    private string _title = string.Empty;
    private string _place = string.Empty;
    private string _notes = string.Empty;
    private string _costText = string.Empty;
    private string _category = "Інше";
    private DateTime _date = DateTime.Today;
    private TimeSpan _time = new(9, 0, 0);
    private bool _hasTime;
    private int _editingId;

    public int TripId { get; set; }

    public ObservableCollection<ItineraryEntry> Entries { get; } = new();

    public ObservableCollection<RouteDay> Days { get; } = new();

    public string TripName { get; private set; } = "Маршрут";

    public bool IsFormOpen { get; private set; }

    public string FormTitle => _editingId == 0 ? "Нова активність" : "Редагування";

    public IReadOnlyList<string> Categories { get; } = ExpenseCategories.All;

    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    public string Place
    {
        get => _place;
        set => SetProperty(ref _place, value);
    }

    public string Notes
    {
        get => _notes;
        set => SetProperty(ref _notes, value);
    }

    public string CostText
    {
        get => _costText;
        set => SetProperty(ref _costText, value);
    }

    public string Category
    {
        get => _category;
        set => SetProperty(ref _category, value);
    }

    public DateTime Date
    {
        get => _date;
        set => SetProperty(ref _date, value);
    }

    public TimeSpan Time
    {
        get => _time;
        set => SetProperty(ref _time, value);
    }

    public bool HasTime
    {
        get => _hasTime;
        set => SetProperty(ref _hasTime, value);
    }

    public bool IsEmpty => Entries.Count == 0;

    public string PlannedCostText { get; private set; } = "0,00 грн";

    public ICommand SaveCommand { get; }

    public ICommand EditCommand { get; }

    public ICommand DeleteCommand { get; }

    public ICommand ToggleCommand { get; }

    public ICommand SelectDayCommand { get; }

    public ICommand ShowFormCommand { get; }

    public ICommand CancelFormCommand { get; }

    public ICommand MenuCommand { get; }

    public ICommand ShowEarlierCommand { get; }

    public ICommand ShowLaterCommand { get; }

    public bool CanShowEarlier { get; private set; }

    public bool CanShowLater { get; private set; }

    public ItineraryViewModel(TripApiService api)
    {
        _api = api;
        SaveCommand = new Command(async () => await SaveAsync());
        EditCommand = new Command<TripActivity>(Edit);
        DeleteCommand = new Command<TripActivity>(async item => await DeleteAsync(item));
        ToggleCommand = new Command<TripActivity>(async item => await ToggleAsync(item));
        SelectDayCommand = new Command<RouteDay>(SelectDay);
        ShowFormCommand = new Command(ShowForm);
        CancelFormCommand = new Command(CloseForm);
        MenuCommand = new Command<TripActivity>(async item => await ShowMenuAsync(item));
        ShowEarlierCommand = new Command(ShowEarlier);
        ShowLaterCommand = new Command(ShowLater);
    }

    private const int DayWindow = 14;
    private DateOnly _rangeStart;
    private DateOnly _rangeEnd;
    private DateOnly _selectedDate;
    private DateOnly _windowStart;

    public async Task LoadAsync()
    {
        if (TripId <= 0 || IsBusy)
            return;

        try
        {
            IsBusy = true;
            var trip = await _api.GetTripAsync(TripId);
            if (trip is not null)
            {
                TripName = trip.Name;
                if (trip.StartDate != _rangeStart || trip.EndDate != _rangeEnd)
                    _windowStart = default;
                _rangeStart = trip.StartDate;
                _rangeEnd = trip.EndDate;
                OnPropertyChanged(nameof(TripName));
                var today = DateOnly.FromDateTime(DateTime.Today);
                if (_selectedDate < _rangeStart || _selectedDate > _rangeEnd || _selectedDate == default)
                {
                    _selectedDate = today >= _rangeStart && today <= _rangeEnd
                        ? today
                        : _rangeStart;
                }

                BuildDays();
                if (_editingId == 0)
                    Date = _selectedDate.ToDateTime(TimeOnly.MinValue);
            }

            var items = await _api.GetActivitiesAsync(TripId);
            Entries.Clear();
            foreach (var item in items.Where(item => item.Date == _selectedDate))
                Entries.Add(new ItineraryEntry { Activity = item });

            var total = items.Sum(item => item.EstimatedCost ?? 0m);
            PlannedCostText = UiFormat.Money(total);
            OnPropertyChanged(nameof(PlannedCostText));
            OnPropertyChanged(nameof(IsEmpty));
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync(
                "Маршрут",
                UiErrors.ForUser(ex, "Не вдалося завантажити маршрут."),
                "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void BuildDays()
    {
        if (_rangeEnd < _rangeStart)
            return;

        var culture = CultureInfo.GetCultureInfo("uk-UA");
        EnsureWindow();
        Days.Clear();
        var end = _windowStart.AddDays(DayWindow - 1);
        if (end > _rangeEnd)
            end = _rangeEnd;

        for (var date = _windowStart; date <= end; date = date.AddDays(1))
        {
            Days.Add(new RouteDay
            {
                Date = date,
                WeekLabel = culture.DateTimeFormat.GetAbbreviatedDayName(date.DayOfWeek),
                MonthLabel = string.Empty,
                DayLabel = date.Day.ToString(),
                IsSelected = date == _selectedDate
            });
        }

        CanShowEarlier = _windowStart > _rangeStart;
        CanShowLater = end < _rangeEnd;
        OnPropertyChanged(nameof(CanShowEarlier));
        OnPropertyChanged(nameof(CanShowLater));
    }

    private void EnsureWindow()
    {
        if (_rangeEnd < _rangeStart)
            return;

        var span = _rangeEnd.DayNumber - _rangeStart.DayNumber + 1;
        if (span <= DayWindow)
        {
            _windowStart = _rangeStart;
            return;
        }

        if (_windowStart == default)
            _windowStart = _selectedDate.AddDays(-2);

        if (_windowStart < _rangeStart)
            _windowStart = _rangeStart;

        if (_windowStart.AddDays(DayWindow - 1) > _rangeEnd)
            _windowStart = _rangeEnd.AddDays(1 - DayWindow);
    }

    private void ShowEarlier()
    {
        if (_windowStart <= _rangeStart)
            return;

        _windowStart = _windowStart.AddDays(-7);
        if (_windowStart < _rangeStart)
            _windowStart = _rangeStart;
        BuildDays();
    }

    private void ShowLater()
    {
        var end = _windowStart.AddDays(DayWindow - 1);
        if (end >= _rangeEnd)
            return;

        _windowStart = _windowStart.AddDays(7);
        if (_windowStart.AddDays(DayWindow - 1) > _rangeEnd)
            _windowStart = _rangeEnd.AddDays(1 - DayWindow);
        BuildDays();
    }

    private async Task ShowMenuAsync(TripActivity? item)
    {
        if (item is null)
            return;

        var status = item.IsCompleted ? "Позначити невиконаною" : "Позначити виконаною";
        var choice = await Shell.Current.DisplayActionSheetAsync(
            item.Title,
            "Скасувати",
            null,
            status,
            "Змінити",
            "Видалити");

        if (choice == status)
            await ToggleAsync(item);
        else if (choice == "Змінити")
            Edit(item);
        else if (choice == "Видалити")
            await DeleteAsync(item);
    }

    private void SelectDay(RouteDay? day)
    {
        if (day is null)
            return;

        _selectedDate = day.Date;
        foreach (var item in Days)
            item.IsSelected = item.Date == _selectedDate;

        if (_editingId == 0)
            Date = _selectedDate.ToDateTime(TimeOnly.MinValue);

        _ = LoadAsync();
    }

    private void ShowForm()
    {
        _editingId = 0;
        Title = string.Empty;
        Place = string.Empty;
        Notes = string.Empty;
        CostText = string.Empty;
        HasTime = false;
        if (_selectedDate != default)
            Date = _selectedDate.ToDateTime(TimeOnly.MinValue);
        IsFormOpen = true;
        OnPropertyChanged(nameof(IsFormOpen));
        OnPropertyChanged(nameof(FormTitle));
    }

    private void CloseForm()
    {
        _editingId = 0;
        IsFormOpen = false;
        OnPropertyChanged(nameof(IsFormOpen));
        OnPropertyChanged(nameof(FormTitle));
    }

    private void Edit(TripActivity? item)
    {
        if (item is null)
            return;

        _editingId = item.Id;
        IsFormOpen = true;
        OnPropertyChanged(nameof(IsFormOpen));
        OnPropertyChanged(nameof(FormTitle));
        Title = item.Title;
        Place = item.Place;
        Notes = item.Notes;
        Category = item.Category;
        Date = item.Date.ToDateTime(TimeOnly.MinValue);
        HasTime = item.Time is not null;
        Time = item.Time?.ToTimeSpan() ?? Time;
        CostText = item.EstimatedCost?.ToString("0.##", CultureInfo.CurrentCulture) ?? string.Empty;
    }

    private async Task SaveAsync()
    {
        if (IsBusy)
            return;

        if (string.IsNullOrWhiteSpace(Title))
        {
            await Shell.Current.DisplayAlertAsync("Маршрут", "Введіть назву активності.", "OK");
            return;
        }

        decimal? cost = null;
        if (!string.IsNullOrWhiteSpace(CostText))
        {
            if (!decimal.TryParse(CostText.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed) ||
                parsed < 0)
            {
                await Shell.Current.DisplayAlertAsync("Маршрут", "Орієнтовна вартість має бути невід'ємною.", "OK");
                return;
            }

            cost = decimal.Round(parsed, 2);
        }

        try
        {
            IsBusy = true;
            await _api.SaveActivityAsync(TripId, new TripActivity
            {
                Id = _editingId,
                TripId = TripId,
                Title = Title.Trim(),
                Place = Place.Trim(),
                Notes = Notes.Trim(),
                Category = Category,
                Date = DateOnly.FromDateTime(Date),
                Time = HasTime ? TimeOnly.FromTimeSpan(Time) : null,
                EstimatedCost = cost
            });
            _editingId = 0;
            IsFormOpen = false;
            OnPropertyChanged(nameof(IsFormOpen));
            OnPropertyChanged(nameof(FormTitle));
            Title = string.Empty;
            Place = string.Empty;
            Notes = string.Empty;
            CostText = string.Empty;
            IsBusy = false;
            await LoadAsync();
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync(
                "Маршрут",
                UiErrors.ForUser(ex, "Не вдалося зберегти активність."),
                "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ToggleAsync(TripActivity? item)
    {
        if (item is null || IsBusy)
            return;

        item.IsCompleted = !item.IsCompleted;
        try
        {
            IsBusy = true;
            await _api.SaveActivityAsync(TripId, item);
            IsBusy = false;
            await LoadAsync();
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync(
                "Маршрут",
                UiErrors.ForUser(ex, "Не вдалося оновити статус."),
                "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task DeleteAsync(TripActivity? item)
    {
        if (item is null)
            return;

        var confirmed = await Shell.Current.DisplayAlertAsync(
            "Видалити активність?",
            item.Title,
            "Видалити",
            "Скасувати");
        if (!confirmed)
            return;

        try
        {
            IsBusy = true;
            await _api.DeleteActivityAsync(TripId, item.Id);
            IsBusy = false;
            await LoadAsync();
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync(
                "Маршрут",
                UiErrors.ForUser(ex, "Не вдалося видалити активність."),
                "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }
}

public class RouteDay : System.ComponentModel.INotifyPropertyChanged
{
    private bool _isSelected;

    public DateOnly Date { get; init; }

    public string WeekLabel { get; init; } = string.Empty;

    public string MonthLabel { get; init; } = string.Empty;

    public string DayLabel { get; init; } = string.Empty;

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value)
                return;

            _isSelected = value;
            PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(IsSelected)));
        }
    }

    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
}

public class ItineraryEntry
{
    public bool IsHeader { get; init; }

    public string Header { get; init; } = string.Empty;

    public TripActivity? Activity { get; init; }

    public bool IsActivity => Activity is not null;
}
