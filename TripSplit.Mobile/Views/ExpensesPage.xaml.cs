using TripSplit.ViewModels;

namespace TripSplit.Views;

[QueryProperty(nameof(TripId), "tripId")]
public partial class ExpensesPage : ContentPage
{
    private readonly ExpensesViewModel _viewModel;

    public string TripId { get; set; } =
        string.Empty;

    public ExpensesPage(
        ExpensesViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;

        BindingContext = _viewModel;
        SizeChanged += (_, _) => UpdateLayout();
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }

    private void UpdateLayout()
    {
        HeaderHost.HorizontalOptions = LayoutOptions.Fill;
        HeaderHost.WidthRequest = -1;
        Body.HorizontalOptions = LayoutOptions.Fill;
        Body.WidthRequest = -1;

        if (Width <= 0)
            return;

        var wide = Width >= ResponsiveLayout.Wide;

        Heading.FontSize = Width >= ResponsiveLayout.Expanded
            ? 36
            : wide
                ? 34
                : 28;

        Grid.SetColumn(Summary, wide ? 1 : 0);
        Grid.SetRow(Summary, 0);
        Grid.SetColumnSpan(Summary, wide ? 1 : 2);
        Grid.SetRowSpan(Summary, wide ? 2 : 1);
        Grid.SetColumn(ListPane, 0);
        Grid.SetRow(ListPane, wide ? 0 : 1);
        Grid.SetColumnSpan(ListPane, wide ? 1 : 2);
        Grid.SetRowSpan(ListPane, wide ? 2 : 1);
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