using TripSplit.ViewModels;

namespace TripSplit.Views;

public partial class ExpensesOverviewPage : ContentPage
{
    private readonly ExpensesOverviewViewModel _viewModel;

    public ExpensesOverviewPage(
        ExpensesOverviewViewModel viewModel)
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
