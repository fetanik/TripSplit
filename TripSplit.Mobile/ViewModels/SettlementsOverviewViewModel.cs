using System.Collections.ObjectModel;
using System.Windows.Input;
using TripSplit.Models;
using TripSplit.Services;

namespace TripSplit.ViewModels;

public class SettlementsOverviewViewModel : BaseViewModel
{
    private readonly TripApiService _tripApiService;

    public ObservableCollection<TripSettlementGroup> Groups { get; }
        = new();

    public bool HasOpenGroups =>
        Groups.Any(group => group.HasTransfers);

    public bool AllSettled =>
        !IsBusy && Groups.Count > 0 && !HasOpenGroups;

    public ICommand OpenBalancesCommand { get; }

    public SettlementsOverviewViewModel(
        TripApiService tripApiService)
    {
        _tripApiService = tripApiService;

        OpenBalancesCommand = new Command<TripSettlementGroup>(
            async group =>
            {
                if (group is null)
                    return;

                await Shell.Current.GoToAsync(
                    $"balances?tripId={group.TripId}");
            });
    }

    public async Task LoadAsync()
    {
        if (IsBusy)
            return;

        try
        {
            IsBusy = true;
            OnPropertyChanged(nameof(AllSettled));

            var groups =
                await _tripApiService.GetOwnerSettlementsAsync();

            Groups.Clear();

            foreach (var group in groups)
                Groups.Add(group);
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync(
                "Помилка",
                UiErrors.ForUser(ex, "Не вдалося завантажити розрахунки."),
                "OK");
        }
        finally
        {
            IsBusy = false;
            OnPropertyChanged(nameof(HasOpenGroups));
            OnPropertyChanged(nameof(AllSettled));
        }
    }
}
