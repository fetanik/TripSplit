using TripSplit.Views;

namespace TripSplit;

public partial class AppShell : Shell
{
    public AppShell(
        MainPage mainPage,
        ExpensesOverviewPage expensesPage,
        SettlementsOverviewPage settlementsPage,
        StatsPage statsPage,
        SettingsPage settingsPage)
    {
        InitializeComponent();

        var sections = new TabBar();

        sections.Items.Add(new ShellContent
        {
            Title = "Подорожі",
            Route = "MainPage",
            Content = mainPage
        });

        sections.Items.Add(new ShellContent
        {
            Title = "Витрати",
            Route = "ExpensesOverview",
            Content = expensesPage
        });

        sections.Items.Add(new ShellContent
        {
            Title = "Розрахунки",
            Route = "SettlementsOverview",
            Content = settlementsPage
        });

        sections.Items.Add(new ShellContent
        {
            Title = "Статистика",
            Route = "Stats",
            Content = statsPage
        });

        sections.Items.Add(new ShellContent
        {
            Title = "Налаштування",
            Route = "Settings",
            Content = settingsPage
        });

        Items.Add(sections);

        Shell.SetTabBarIsVisible(this, false);
        Shell.SetNavBarIsVisible(this, false);
        HideShellChrome(mainPage);
        HideShellChrome(expensesPage);
        HideShellChrome(settlementsPage);
        HideShellChrome(statsPage);
        HideShellChrome(settingsPage);

        Routing.RegisterRoute(
            nameof(AddTripPage),
            typeof(AddTripPage));

        Routing.RegisterRoute(
            nameof(ItineraryPage),
            typeof(ItineraryPage));

        Routing.RegisterRoute(
            nameof(ChecklistPage),
            typeof(ChecklistPage));

        Routing.RegisterRoute(
            nameof(TripDetailsPage),
            typeof(TripDetailsPage));

        Routing.RegisterRoute(
            nameof(ParticipantsPage),
            typeof(ParticipantsPage));

        Routing.RegisterRoute(
            nameof(ExpensesPage),
            typeof(ExpensesPage));

        Routing.RegisterRoute(
            "expense-form",
            typeof(ExpenseFormPage));

        Routing.RegisterRoute(
            "balances",
            typeof(BalancesPage));
    }

    private static void HideShellChrome(Page page)
    {
        Shell.SetTabBarIsVisible(page, false);
        Shell.SetNavBarIsVisible(page, false);
    }
}