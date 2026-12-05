using TripSplit.ViewModels;

namespace TripSplit.Views;

public partial class SettlementsOverviewPage : ContentPage
{
    private readonly SettlementsOverviewViewModel _viewModel;

    public SettlementsOverviewPage(
        SettlementsOverviewViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadAsync();
    }
}
