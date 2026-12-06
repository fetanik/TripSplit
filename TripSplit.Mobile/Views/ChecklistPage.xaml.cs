using TripSplit.ViewModels;

namespace TripSplit.Views;

[QueryProperty(nameof(TripId), "tripId")]
public partial class ChecklistPage : ContentPage
{
    private readonly ChecklistViewModel _viewModel;

    public string TripId { get; set; } = string.Empty;

    public ChecklistPage(ChecklistViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!int.TryParse(TripId, out var tripId))
            return;

        _viewModel.TripId = tripId;
        Chrome.TripId = tripId;
        await _viewModel.LoadAsync();
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }

    private void OnItemChecked(object? sender, CheckedChangedEventArgs e)
    {
        if (sender is not CheckBox box || box.BindingContext is not ChecklistRow row || row.Item is null)
            return;

        if (row.Item.IsCompleted == e.Value)
            return;

        _viewModel.ToggleCommand.Execute(row.Item);
    }
}
