using TripSplit.ViewModels;

namespace TripSplit.Views;

[QueryProperty(nameof(TripId), "tripId")]
[QueryProperty(nameof(ExpenseId), "expenseId")]
public partial class ExpenseFormPage : ContentPage
{
    private readonly ExpenseFormViewModel _viewModel;

    public string TripId { get; set; } =
        string.Empty;

    public string ExpenseId { get; set; } =
        string.Empty;

    public ExpenseFormPage(
        ExpenseFormViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;

        BindingContext = _viewModel;
        SizeChanged += (_, _) => UpdateLayout();
    }

    private void UpdateLayout()
    {
        ContentHost.HorizontalOptions = LayoutOptions.Center;
        ContentHost.MaximumWidthRequest = 880;
        ContentHost.WidthRequest = -1;

        if (Width <= 0)
            return;

        var wide = Width >= ResponsiveLayout.Wide;

        Heading.FontSize = wide ? 34 : 28;
        Grid.SetColumnSpan(LeftFields, wide ? 1 : 2);
        Grid.SetRow(RightFields, wide ? 0 : 1);
        Grid.SetColumn(RightFields, wide ? 1 : 0);
        Grid.SetColumnSpan(RightFields, wide ? 1 : 2);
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

        if (int.TryParse(
                ExpenseId,
                out var expenseId))
        {
            _viewModel.ExpenseId =
                expenseId;
        }
        else
        {
            _viewModel.ExpenseId = 0;
        }

        await _viewModel.LoadAsync();
    }
}