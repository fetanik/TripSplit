using TripSplit.Models;
using Microsoft.Maui.Controls.Shapes;
using TripSplit.ViewModels;
using TripSplit.Views;

namespace TripSplit;

public partial class MainPage : ContentPage
{
    private readonly MainViewModel _viewModel;
    private bool _rendering;

    public MainPage(MainViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
        SizeChanged += (_, _) => RenderTrips();
        _viewModel.VisibleTrips.CollectionChanged += (_, _) => RenderTrips();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.LoadTripsCommand.Execute(null);
    }

    private void RenderTrips()
    {
        if (_rendering || TripFlex is null)
            return;

        _rendering = true;
        try
        {
            var wide = Width >= ResponsiveLayout.Wide;
            Heading.FontSize = wide ? 36 : 29;
            ContentHost.Padding = wide
                ? new Thickness(36, 8, 36, 40)
                : new Thickness(18, 8, 18, 28);
            ArrangeStats(wide);
            ArrangeFilters(wide);

            var columns = !wide
                ? 1
                : Width >= ResponsiveLayout.Expanded ? 3 : 2;
            var inner = Math.Max(280, ContentHost.Width > 0 ? ContentHost.Width : Width - 80);
            var cardWidth = Math.Max(240, (inner - 16 * columns) / columns);

            TripFlex.Children.Clear();

            if (_viewModel.VisibleTrips.Count == 0)
                return;

            var template = (DataTemplate)Resources["TripCard"];

            foreach (var trip in _viewModel.VisibleTrips)
            {
                if (template.CreateContent() is not View card)
                    continue;

                card.BindingContext = trip;
                card.WidthRequest = cardWidth;
                TripFlex.Children.Add(card);
            }

            var create = new Border
            {
                WidthRequest = cardWidth,
                HeightRequest = wide ? 280 : 150,
                Margin = new Thickness(0, 0, 16, 16),
                BackgroundColor = Color.FromArgb("#88FFFFFF"),
                Stroke = Color.FromArgb("#CFD3D8"),
                StrokeThickness = 1.5,
                StrokeDashArray = new DoubleCollection { 5, 4 },
                StrokeShape = new RoundRectangle
                {
                    CornerRadius = 20
                },
                Content = new VerticalStackLayout
                {
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                    Spacing = 6,
                    Children =
                    {
                        new Label
                        {
                            Text = "Нова пригода",
                            FontFamily = "OpenSansSemibold",
                            FontSize = 14,
                            TextColor = Color.FromArgb("#10213B"),
                            HorizontalTextAlignment = TextAlignment.Center
                        },
                        new Label
                        {
                            Text = "Додайте місце і дати",
                            FontSize = 12,
                            TextColor = Color.FromArgb("#687587"),
                            HorizontalTextAlignment = TextAlignment.Center
                        }
                    }
                }
            };
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) => _viewModel.AddTripCommand.Execute(null);
            create.GestureRecognizers.Add(tap);
            TripFlex.Children.Add(create);
        }
        finally
        {
            _rendering = false;
        }
    }

    private void ArrangeFilters(bool wide)
    {
        var padding = wide
            ? new Thickness(14, 0)
            : new Thickness(10, 0);

        FilterCurrent.Padding = padding;
        FilterUpcoming.Padding = padding;
        FilterPast.Padding = padding;
        FilterBar.HorizontalOptions = LayoutOptions.Start;
        FilterGrid.ColumnDefinitions =
        [
            new ColumnDefinition(GridLength.Auto),
            new ColumnDefinition(GridLength.Auto),
            new ColumnDefinition(GridLength.Auto)
        ];
        FilterGrid.RowDefinitions = [new RowDefinition(GridLength.Auto)];
        Place(FilterCurrent, 0, 0);
        Place(FilterUpcoming, 1, 0);
        Place(FilterPast, 2, 0);
    }

    private void ArrangeStats(bool wide)
    {
        if (wide)
        {
            StatsGrid.RowDefinitions =
            [
                new RowDefinition(GridLength.Auto)
            ];
            StatsGrid.ColumnDefinitions =
            [
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star)
            ];
            Place(StatCurrent, column: 0, row: 0);
            Place(StatUpcoming, column: 1, row: 0);
            Place(StatPast, column: 2, row: 0);
            Place(StatNext, column: 3, row: 0);
            return;
        }

        StatsGrid.RowDefinitions =
        [
            new RowDefinition(GridLength.Auto),
            new RowDefinition(GridLength.Auto)
        ];
        StatsGrid.ColumnDefinitions =
        [
            new ColumnDefinition(GridLength.Star),
            new ColumnDefinition(GridLength.Star)
        ];
        Place(StatCurrent, column: 0, row: 0);
        Place(StatUpcoming, column: 1, row: 0);
        Place(StatPast, column: 0, row: 1);
        Place(StatNext, column: 1, row: 1);
    }

    private static void Place(BindableObject view, int column, int row)
    {
        view.SetValue(Grid.ColumnProperty, column);
        view.SetValue(Grid.RowProperty, row);
        view.SetValue(Grid.ColumnSpanProperty, 1);
    }
}
