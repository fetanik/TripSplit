using System.Collections.ObjectModel;
using System.Windows.Input;
using TripSplit.Models;
using TripSplit.Services;

namespace TripSplit.ViewModels;

public class ChecklistRow
{
    public bool IsHeader { get; init; }

    public string Header { get; init; } = string.Empty;

    public ChecklistItem? Item { get; init; }

    public bool IsItem => Item is not null;
}

public class ChecklistViewModel : BaseViewModel
{
    private readonly TripApiService _api;
    private string _title = string.Empty;
    private string _category = "Інше";
    private string _filter = "Усі";
    private int _editingId;
    private List<ChecklistItem> _all = [];

    public int TripId { get; set; }

    public ObservableCollection<ChecklistItem> Items { get; } = new();

    public ObservableCollection<ChecklistRow> Rows { get; } = new();

    public string PercentText { get; private set; } = "0%";

    public IReadOnlyList<string> Categories { get; } = ChecklistCategories.All;

    public IReadOnlyList<string> Filters { get; } = ["Усі", "Невиконані", "Виконані"];

    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    public string Category
    {
        get => _category;
        set => SetProperty(ref _category, value);
    }

    public string Filter
    {
        get => _filter;
        set
        {
            if (SetProperty(ref _filter, value))
                ApplyFilter();
        }
    }

    public bool IsEmpty => Items.Count == 0;

    public string SaveButtonText { get; private set; } = "Додати пункт";

    public string ProgressText { get; private set; } = "0 з 0";

    public double Progress { get; private set; }

    public ICommand SaveCommand { get; }

    public ICommand EditCommand { get; }

    public ICommand TemplateCommand { get; }

    public ICommand ToggleCommand { get; }

    public ICommand DeleteCommand { get; }

    public ChecklistViewModel(TripApiService api)
    {
        _api = api;
        SaveCommand = new Command(async () => await SaveAsync());
        EditCommand = new Command<ChecklistItem>(Edit);
        TemplateCommand = new Command(async () => await AddTemplateAsync());
        ToggleCommand = new Command<ChecklistItem>(async item => await ToggleAsync(item));
        DeleteCommand = new Command<ChecklistItem>(async item => await DeleteAsync(item));
    }

    public async Task LoadAsync()
    {
        if (TripId <= 0 || IsBusy)
            return;

        try
        {
            IsBusy = true;
            _all = await _api.GetChecklistAsync(TripId);
            var done = _all.Count(item => item.IsCompleted);
            ProgressText = $"{done} з {_all.Count}";
            Progress = _all.Count == 0 ? 0 : (double)done / _all.Count;
            PercentText = _all.Count == 0
                ? "0%"
                : $"{Math.Round(Progress * 100):0}%";
            OnPropertyChanged(nameof(ProgressText));
            OnPropertyChanged(nameof(PercentText));
            OnPropertyChanged(nameof(Progress));
            ApplyFilter();
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync(
                "Підготовка",
                UiErrors.ForUser(ex, "Не вдалося завантажити чекліст."),
                "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ApplyFilter()
    {
        Items.Clear();
        Rows.Clear();
        var visible = _all.Where(item => Filter switch
        {
            "Виконані" => item.IsCompleted,
            "Невиконані" => !item.IsCompleted,
            _ => true
        }).ToList();

        foreach (var item in visible)
            Items.Add(item);

        foreach (var category in ChecklistCategories.All)
        {
            var group = visible
                .Where(item => item.Category == category)
                .ToList();
            if (group.Count == 0)
                continue;

            Rows.Add(new ChecklistRow { IsHeader = true, Header = category });
            foreach (var item in group)
                Rows.Add(new ChecklistRow { Item = item });
        }

        var known = ChecklistCategories.All.ToHashSet();
        foreach (var item in visible.Where(item => !known.Contains(item.Category)))
            Rows.Add(new ChecklistRow { Item = item });

        OnPropertyChanged(nameof(IsEmpty));
    }

    private async Task SaveAsync()
    {
        if (IsBusy)
            return;

        if (string.IsNullOrWhiteSpace(Title))
        {
            await Shell.Current.DisplayAlertAsync("Підготовка", "Введіть назву пункту.", "OK");
            return;
        }

        try
        {
            IsBusy = true;
            var existing = _all.FirstOrDefault(item => item.Id == _editingId);
            await _api.SaveChecklistItemAsync(TripId, new ChecklistItem
            {
                Id = _editingId,
                TripId = TripId,
                Title = Title.Trim(),
                Category = Category,
                IsCompleted = existing?.IsCompleted ?? false
            });
            _editingId = 0;
            Title = string.Empty;
            SaveButtonText = "Додати пункт";
            OnPropertyChanged(nameof(SaveButtonText));
            IsBusy = false;
            await LoadAsync();
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync(
                "Підготовка",
                UiErrors.ForUser(ex, "Не вдалося зберегти пункт."),
                "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void Edit(ChecklistItem? item)
    {
        if (item is null)
            return;

        _editingId = item.Id;
        Title = item.Title;
        Category = item.Category;
        SaveButtonText = "Зберегти зміни";
        OnPropertyChanged(nameof(SaveButtonText));
    }

    private async Task AddTemplateAsync()
    {
        if (IsBusy)
            return;

        try
        {
            IsBusy = true;
            await _api.AddChecklistTemplateAsync(TripId);
            IsBusy = false;
            await LoadAsync();
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync(
                "Підготовка",
                UiErrors.ForUser(ex, "Не вдалося додати шаблон."),
                "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ToggleAsync(ChecklistItem? item)
    {
        if (item is null || IsBusy)
            return;

        item.IsCompleted = !item.IsCompleted;
        try
        {
            IsBusy = true;
            await _api.SaveChecklistItemAsync(TripId, item);
            IsBusy = false;
            await LoadAsync();
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync(
                "Підготовка",
                UiErrors.ForUser(ex, "Не вдалося оновити пункт."),
                "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task DeleteAsync(ChecklistItem? item)
    {
        if (item is null)
            return;

        var confirmed = await Shell.Current.DisplayAlertAsync(
            "Видалити пункт?",
            item.Title,
            "Видалити",
            "Скасувати");
        if (!confirmed)
            return;

        try
        {
            IsBusy = true;
            await _api.DeleteChecklistItemAsync(TripId, item.Id);
            IsBusy = false;
            await LoadAsync();
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync(
                "Підготовка",
                UiErrors.ForUser(ex, "Не вдалося видалити пункт."),
                "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }
}
