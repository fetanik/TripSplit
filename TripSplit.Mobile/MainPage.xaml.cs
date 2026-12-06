using System.Globalization;
using Microsoft.Maui.Controls.Shapes;
using TripSplit.ViewModels;
using TripSplit.Views;

namespace TripSplit;

public partial class MainPage : ContentPage
{
    private readonly MainViewModel _viewModel;
    private bool _rendering;
    private DateOnly _calendarMonth = new(DateTime.Today.Year, DateTime.Today.Month, 1);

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
            var expanded = Width >= ResponsiveLayout.Expanded;
            Heading.FontSize = expanded ? 26 : 22;
            ContentHost.Padding = new Thickness(0);
            ArrangeDashboard(expanded);
            ArrangeStats(expanded);
            ArrangeFilters(expanded);
            RenderFeatured();
            RenderList();
            RenderSchedule();
            RenderCalendar();
        }
        finally
        {
            _rendering = false;
        }
    }

    private void ArrangeDashboard(bool expanded)
    {
        if (expanded)
        {
            Dashboard.ColumnDefinitions =
            [
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(new GridLength(290))
            ];
            Dashboard.RowDefinitions = [new RowDefinition(GridLength.Auto)];
            Grid.SetColumn(Rail, 1);
            Grid.SetRow(Rail, 0);
            return;
        }

        Dashboard.ColumnDefinitions = [new ColumnDefinition(GridLength.Star)];
        Dashboard.RowDefinitions =
        [
            new RowDefinition(GridLength.Auto),
            new RowDefinition(GridLength.Auto)
        ];
        Grid.SetColumn(Rail, 0);
        Grid.SetRow(Rail, 1);
    }

    private void RenderFeatured()
    {
        FeaturedHost.Children.Clear();
        FeaturedHost.ColumnDefinitions.Clear();
        if (_viewModel.FeaturedTrips.Count == 0)
            return;

        var template = (DataTemplate)Resources["FeaturedCard"];
        var column = 0;
        foreach (var trip in _viewModel.FeaturedTrips)
        {
            if (template.CreateContent() is not View card)
                continue;

            FeaturedHost.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            card.BindingContext = trip;
            card.HorizontalOptions = LayoutOptions.Fill;
            FeaturedHost.Add(card, column, 0);
            column++;
        }
    }

    private void RenderList()
    {
        TripFlex.Children.Clear();
        if (_viewModel.VisibleTrips.Count == 0)
            return;

        var template = (DataTemplate)Resources["TripCard"];
        foreach (var trip in _viewModel.VisibleTrips)
        {
            if (template.CreateContent() is not View card)
                continue;

            card.BindingContext = trip;
            card.HorizontalOptions = LayoutOptions.Fill;
            TripFlex.Children.Add(card);
        }
    }

    private void RenderSchedule()
    {
        ScheduleHost.Children.Clear();
        foreach (var trip in _viewModel.ScheduleTrips)
        {
            var row = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(new GridLength(56)),
                    new ColumnDefinition(GridLength.Star)
                },
                ColumnSpacing = 10,
                BindingContext = trip
            };
            row.Add(new Border
            {
                WidthRequest = 56,
                HeightRequest = 56,
                Padding = 0,
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = 12 },
                Content = new Image
                {
                    Source = trip.CoverImage,
                    Aspect = Aspect.AspectFill,
                    HeightRequest = 56,
                    WidthRequest = 56
                }
            });
            row.Add(new VerticalStackLayout
            {
                Spacing = 2,
                VerticalOptions = LayoutOptions.Center,
                Children =
                {
                    new Label
                    {
                        Text = trip.Name,
                        FontFamily = "OpenSansSemibold",
                        FontSize = 14,
                        LineBreakMode = LineBreakMode.TailTruncation
                    },
                    new Label
                    {
                        Text = trip.DateRangeText,
                        FontSize = 12,
                        TextColor = Color.FromArgb("#757D75")
                    }
                }
            }, 1, 0);
            var tap = new TapGestureRecognizer
            {
                Command = _viewModel.OpenTripCommand,
                CommandParameter = trip
            };
            row.GestureRecognizers.Add(tap);
            ScheduleHost.Children.Add(row);
        }
    }

    private void OnPreviousMonth(object? sender, EventArgs e)
    {
        _calendarMonth = _calendarMonth.AddMonths(-1);
        RenderCalendar();
    }

    private void OnNextMonth(object? sender, EventArgs e)
    {
        _calendarMonth = _calendarMonth.AddMonths(1);
        RenderCalendar();
    }

    private void RenderCalendar()
    {
        CalendarHost.Children.Clear();
        CalendarHost.RowDefinitions.Clear();
        CalendarHost.ColumnDefinitions.Clear();
        for (var column = 0; column < 7; column++)
            CalendarHost.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

        var culture = CultureInfo.GetCultureInfo("uk-UA");
        MonthLabel.Text = _calendarMonth.ToString("MMMM yyyy", culture);
        string[] names = ["Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Нд"];
        CalendarHost.RowDefinitions.Add(new RowDefinition(new GridLength(22)));
        for (var column = 0; column < 7; column++)
        {
            CalendarHost.Add(new Label
            {
                Text = names[column],
                FontSize = 11,
                TextColor = Color.FromArgb("#757D75"),
                HorizontalTextAlignment = TextAlignment.Center
            }, column, 0);
        }

        var firstWeekday = ((int)_calendarMonth.DayOfWeek + 6) % 7;
        var days = DateTime.DaysInMonth(_calendarMonth.Year, _calendarMonth.Month);
        for (var day = 1; day <= days; day++)
        {
            var index = firstWeekday + day - 1;
            var row = index / 7 + 1;
            var column = index % 7;
            while (CalendarHost.RowDefinitions.Count <= row)
                CalendarHost.RowDefinitions.Add(new RowDefinition(new GridLength(34)));

            var date = new DateOnly(_calendarMonth.Year, _calendarMonth.Month, day);
            var todayDate = DateOnly.FromDateTime(DateTime.Today);
            var today = date == todayDate;
            bool Inside(Models.Trip trip) => date >= trip.StartDate && date <= trip.EndDate;
            var current = _viewModel.Trips.Any(trip =>
                Inside(trip) && trip.StartDate <= todayDate && trip.EndDate >= todayDate);
            var future = !current && _viewModel.Trips.Any(trip =>
                Inside(trip) && trip.StartDate > todayDate);
            var past = !current && !future && _viewModel.Trips.Any(Inside);
            CalendarHost.Add(new Border
            {
                WidthRequest = 28,
                HeightRequest = 28,
                StrokeThickness = today ? 2 : 0,
                Stroke = Color.FromArgb("#32733B"),
                BackgroundColor = current
                    ? Color.FromArgb("#4A914D")
                    : future
                        ? Color.FromArgb("#849A53")
                        : past
                            ? Color.FromArgb("#D5E0D2")
                            : Colors.Transparent,
                StrokeShape = new Ellipse(),
                HorizontalOptions = LayoutOptions.Center,
                Content = new Label
                {
                    Text = day.ToString(),
                    FontSize = 12,
                    FontFamily = today ? "OpenSansSemibold" : "OpenSansRegular",
                    TextColor = current || future ? Colors.White : Color.FromArgb("#303B32"),
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center
                }
            }, column, row);
        }
    }

    private void ArrangeFilters(bool wide)
    {
        var padding = new Thickness(18, 0);
        FilterCurrent.Padding = padding;
        FilterUpcoming.Padding = padding;
        FilterPast.Padding = padding;
        FilterAll.Padding = padding;
        FilterBar.HorizontalOptions = LayoutOptions.Start;
        FilterBar.ColumnDefinitions =
        [
            new ColumnDefinition(GridLength.Auto),
            new ColumnDefinition(GridLength.Auto),
            new ColumnDefinition(GridLength.Auto),
            new ColumnDefinition(GridLength.Auto)
        ];
        FilterBar.ColumnSpacing = wide ? 8 : 8;
        FilterBar.RowDefinitions = [new RowDefinition(GridLength.Auto)];
        Place(FilterCurrent, 0, 0);
        Place(FilterUpcoming, 1, 0);
        Place(FilterPast, 2, 0);
        Place(FilterAll, 3, 0);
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
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star)
            ];
            StatsGrid.ColumnSpacing = 16;
            StatsGrid.RowSpacing = 0;
            Place(StatCurrent, column: 0, row: 0);
            Place(StatDivider1, column: 1, row: 0);
            Place(StatUpcoming, column: 2, row: 0);
            Place(StatDivider2, column: 3, row: 0);
            Place(StatPast, column: 4, row: 0);
            SetDivider(StatDivider1, vertical: true);
            SetDivider(StatDivider2, vertical: true);
            return;
        }

        StatsGrid.RowDefinitions =
        [
            new RowDefinition(GridLength.Auto),
            new RowDefinition(GridLength.Auto),
            new RowDefinition(GridLength.Auto),
            new RowDefinition(GridLength.Auto),
            new RowDefinition(GridLength.Auto)
        ];
        StatsGrid.ColumnDefinitions =
        [
            new ColumnDefinition(GridLength.Star)
        ];
        StatsGrid.ColumnSpacing = 0;
        StatsGrid.RowSpacing = 8;
        Place(StatCurrent, column: 0, row: 0);
        Place(StatDivider1, column: 0, row: 1);
        Place(StatUpcoming, column: 0, row: 2);
        Place(StatDivider2, column: 0, row: 3);
        Place(StatPast, column: 0, row: 4);
        SetDivider(StatDivider1, vertical: false);
        SetDivider(StatDivider2, vertical: false);
    }

    private static void SetDivider(BoxView divider, bool vertical)
    {
        if (vertical)
        {
            divider.WidthRequest = 1;
            divider.HeightRequest = 32;
            divider.HorizontalOptions = LayoutOptions.Center;
            divider.VerticalOptions = LayoutOptions.Center;
            return;
        }

        divider.WidthRequest = -1;
        divider.HeightRequest = 1;
        divider.HorizontalOptions = LayoutOptions.Fill;
        divider.VerticalOptions = LayoutOptions.Center;
    }

    private static void Place(BindableObject view, int column, int row)
    {
        view.SetValue(Grid.ColumnProperty, column);
        view.SetValue(Grid.RowProperty, row);
        view.SetValue(Grid.ColumnSpanProperty, 1);
    }
}
