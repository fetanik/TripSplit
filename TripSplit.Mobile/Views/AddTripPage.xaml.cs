using TripSplit.ViewModels;

namespace TripSplit.Views;

[QueryProperty(nameof(TripId), "tripId")]
public partial class AddTripPage : ContentPage
{
    private readonly AddTripViewModel _viewModel;

    public string TripId { get; set; } = string.Empty;

    public AddTripPage(
        AddTripViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;
        BindingContext = viewModel;
        SizeChanged += (_, _) => UpdateLayout();
    }

    private void UpdateLayout()
    {
        ContentHost.HorizontalOptions = LayoutOptions.Center;
        ContentHost.MaximumWidthRequest = 720;
        ContentHost.WidthRequest = -1;

        if (Width <= 0)
            return;

        var wide = Width >= ResponsiveLayout.Wide;

        Heading.FontSize = wide ? 34 : 28;
        Grid.SetColumnSpan(StartBlock, wide ? 1 : 2);
        Grid.SetRow(EndBlock, wide ? 0 : 1);
        Grid.SetColumn(EndBlock, wide ? 1 : 0);
        Grid.SetColumnSpan(EndBlock, wide ? 1 : 2);
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        UpdateLayout();

        if (!int.TryParse(TripId, out var tripId) || tripId <= 0)
            return;

        Heading.Text = "Редагувати подорож";
        Subtitle.Text = "Оновіть назву, місце і дати.";
        SaveButton.Text = "Зберегти зміни";
        await _viewModel.LoadAsync(tripId);
    }
}