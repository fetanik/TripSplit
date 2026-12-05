using TripSplit.ViewModels;

namespace TripSplit.Views;

[QueryProperty(nameof(TripId), "tripId")]
public partial class BalancesPage : ContentPage
{
    private readonly BalancesViewModel _viewModel;

    public string TripId { get; set; } =
        string.Empty;

    public BalancesPage(
        BalancesViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;

        BindingContext = _viewModel;
        SizeChanged += (_, _) => UpdateLayout();
    }

    private void UpdateLayout()
    {
        ContentHost.HorizontalOptions = LayoutOptions.Fill;
        ContentHost.WidthRequest = -1;

        if (Width <= 0)
            return;

        var wide = Width >= ResponsiveLayout.Wide;

        Heading.FontSize = Width >= ResponsiveLayout.Expanded
            ? 36
            : wide
                ? 34
                : 28;

        Grid.SetColumnSpan(BalanceColumn, wide ? 1 : 2);
        Grid.SetRow(SettleColumn, wide ? 0 : 1);
        Grid.SetColumn(SettleColumn, wide ? 1 : 0);
        Grid.SetColumnSpan(SettleColumn, wide ? 1 : 2);

        var modalWidth = Math.Min(520, Math.Max(280, Width - 48));
        PayCard.WidthRequest = modalWidth;
        ConfirmCard.WidthRequest = modalWidth;
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (!int.TryParse(
                TripId,
                out var tripId))
        {
            return;
        }

        _viewModel.TripId =
            tripId;

        Chrome.TripId = tripId;

        await _viewModel.LoadAsync();
    }
}