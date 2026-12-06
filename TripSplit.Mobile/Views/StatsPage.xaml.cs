using TripSplit.ViewModels;

namespace TripSplit.Views;

public partial class StatsPage : ContentPage
{
    private readonly StatsViewModel _viewModel;

    public StatsPage(StatsViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
        SizeChanged += (_, _) => Arrange();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        Arrange();
        await _viewModel.LoadAsync();
    }

    private void Arrange()
    {
        var wide = Width >= ResponsiveLayout.Wide;
        var compact = Width < 480;
        Heading.FontSize = wide ? 36 : 29;
        ContentHost.Padding = wide
            ? new Thickness(36, 8, 36, 40)
            : new Thickness(18, 8, 18, 28);

        if (compact)
        {
            SetColumns(SummaryGrid, 1);
            Place(SummaryTotal, 0, 0);
            Place(SummaryTrips, 0, 1);
            Place(SummaryExpenses, 0, 2);
            SetColumns(FinanceGrid, 1);
            Place(FinanceBudget, 0, 0);
            Place(FinanceDebt, 0, 1);
            Place(FinancePaid, 0, 2);
            SetColumns(InsightGrid, 1);
            Place(InsightTrip, 0, 0);
            Place(InsightLargest, 0, 1);
            Place(InsightAverage, 0, 2);
            Place(InsightPerson, 0, 3);
            Place(InsightPayer, 0, 4);
        }
        else if (!wide)
        {
            SetColumns(SummaryGrid, 3);
            Place(SummaryTotal, 0, 0);
            Place(SummaryTrips, 1, 0);
            Place(SummaryExpenses, 2, 0);
            SetColumns(FinanceGrid, 3);
            Place(FinanceBudget, 0, 0);
            Place(FinanceDebt, 1, 0);
            Place(FinancePaid, 2, 0);
            SetColumns(InsightGrid, 2);
            Place(InsightTrip, 0, 0);
            Place(InsightLargest, 1, 0);
            Place(InsightAverage, 0, 1);
            Place(InsightPerson, 1, 1);
            Place(InsightPayer, 0, 2);
        }
        else
        {
            SetColumns(SummaryGrid, 3);
            Place(SummaryTotal, 0, 0);
            Place(SummaryTrips, 1, 0);
            Place(SummaryExpenses, 2, 0);
            SetColumns(FinanceGrid, 3);
            Place(FinanceBudget, 0, 0);
            Place(FinanceDebt, 1, 0);
            Place(FinancePaid, 2, 0);
            SetColumns(InsightGrid, 3);
            Place(InsightTrip, 0, 0);
            Place(InsightLargest, 1, 0);
            Place(InsightAverage, 2, 0);
            Place(InsightPerson, 0, 1);
            Place(InsightPayer, 1, 1);
        }

        PayerChart.HeightRequest = wide ? 230 : 320;

        if (wide)
        {
            ChartPair.ColumnDefinitions =
            [
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Star)
            ];
            ChartPair.RowDefinitions = [new RowDefinition(GridLength.Auto)];
            Place(PayerCard, 0, 0);
            Place(TrendCard, 1, 0);
            return;
        }

        ChartPair.ColumnDefinitions = [new ColumnDefinition(GridLength.Star)];
        ChartPair.RowDefinitions =
        [
            new RowDefinition(GridLength.Auto),
            new RowDefinition(GridLength.Auto)
        ];
        Place(PayerCard, 0, 0);
        Place(TrendCard, 0, 1);
    }

    private static void SetColumns(Grid grid, int count)
    {
        var columns = new ColumnDefinitionCollection();
        var rows = new RowDefinitionCollection();
        var rowCount = count switch
        {
            1 => 5,
            2 => 3,
            _ => 2
        };

        for (var i = 0; i < count; i++)
            columns.Add(new ColumnDefinition(GridLength.Star));

        for (var i = 0; i < rowCount; i++)
            rows.Add(new RowDefinition(GridLength.Auto));

        grid.ColumnDefinitions = columns;
        grid.RowDefinitions = rows;
    }

    private static void Place(BindableObject view, int column, int row)
    {
        view.SetValue(Grid.ColumnProperty, column);
        view.SetValue(Grid.RowProperty, row);
        view.SetValue(Grid.ColumnSpanProperty, 1);
    }
}
