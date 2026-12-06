using TripSplit.ViewModels;

namespace TripSplit.Views;

[QueryProperty(nameof(TripId), "tripId")]
public partial class ItineraryPage : ContentPage
{
    private readonly ItineraryViewModel _viewModel;

    public string TripId { get; set; } = string.Empty;

    public ItineraryPage(ItineraryViewModel viewModel)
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
        Chrome.TripTitle = _viewModel.TripName;
        Arrange();
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        Arrange();
    }

    private void Arrange()
    {
        if (RouteGrid is null || Width <= 0)
            return;

        var wide = Width >= ResponsiveLayout.Wide;
        if (wide)
        {
            RouteGrid.ColumnDefinitions =
            [
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(new GridLength(320))
            ];
            RouteGrid.RowDefinitions = [new RowDefinition(GridLength.Auto)];
            Grid.SetColumn(FormCard, 1);
            Grid.SetRow(FormCard, 0);
            return;
        }

        RouteGrid.ColumnDefinitions = [new ColumnDefinition(GridLength.Star)];
        RouteGrid.RowDefinitions =
        [
            new RowDefinition(GridLength.Auto),
            new RowDefinition(GridLength.Auto)
        ];
        Grid.SetColumn(FormCard, 0);
        Grid.SetRow(FormCard, 1);
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }
}
