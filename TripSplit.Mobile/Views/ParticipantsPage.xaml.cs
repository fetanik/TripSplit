using TripSplit.ViewModels;

namespace TripSplit.Views;

[QueryProperty(nameof(TripId), "tripId")]
public partial class ParticipantsPage : ContentPage
{
    public static readonly BindableProperty CardWidthProperty =
        BindableProperty.Create(
            nameof(CardWidth),
            typeof(double),
            typeof(ParticipantsPage),
            320d);

    private readonly ParticipantsViewModel _viewModel;

    public double CardWidth
    {
        get => (double)GetValue(CardWidthProperty);
        set => SetValue(CardWidthProperty, value);
    }

    public string TripId { get; set; } =
        string.Empty;

    public ParticipantsPage(
        ParticipantsViewModel viewModel)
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
        ListHost.HorizontalOptions = LayoutOptions.Fill;
        ListHost.WidthRequest = -1;
        ContentHost.HorizontalOptions = LayoutOptions.Fill;
        ContentHost.WidthRequest = -1;

        var hostWidth = ResponsiveLayout.MainWidth(Width);

        if (hostWidth <= 0)
            return;

        Heading.FontSize = Width >= ResponsiveLayout.Expanded
            ? 36
            : Width >= ResponsiveLayout.Wide
                ? 34
                : 28;

        var columns = Width >= ResponsiveLayout.Expanded
            ? 3
            : Width >= ResponsiveLayout.Wide
                ? 2
                : 1;

        CardWidth = Math.Max(220, hostWidth / columns - 16);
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