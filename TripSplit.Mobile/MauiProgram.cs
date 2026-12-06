using Microsoft.Extensions.Logging;
using Microsoft.Maui.Handlers;
using TripSplit.Services;
using TripSplit.ViewModels;
using TripSplit.Views;

namespace TripSplit;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder =
            MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>()
            .ConfigureFonts(
                fonts =>
                {
                    fonts.AddFont(
                        "OpenSans-Regular.ttf",
                        "OpenSansRegular");

                    fonts.AddFont(
                        "OpenSans-Semibold.ttf",
                        "OpenSansSemibold");
                });

        // --------------------
        // Services
        // --------------------

        builder.Services
            .AddSingleton<AuthService>(
                _ =>
                    new AuthService(
                        new HttpClient
                        {
                            BaseAddress =
                                new Uri(
                                    TripApiService.BaseAddress)
                        }));

        builder.Services
            .AddSingleton<TripApiService>(
                serviceProvider =>
                    new TripApiService(
                        new HttpClient
                        {
                            BaseAddress =
                                new Uri(
                                    TripApiService.BaseAddress)
                        },
                        serviceProvider
                            .GetRequiredService<AuthService>()));

        builder.Services
            .AddSingleton<AppNavigationService>();

        // --------------------
        // ViewModels
        // --------------------

        builder.Services
            .AddTransient<LoginViewModel>();

        builder.Services
            .AddTransient<RegisterViewModel>();

        builder.Services
            .AddTransient<MainViewModel>();

        builder.Services
            .AddTransient<AddTripViewModel>();

        builder.Services
            .AddTransient<ItineraryViewModel>();

        builder.Services
            .AddTransient<ChecklistViewModel>();

        builder.Services
            .AddTransient<TripDetailsViewModel>();

        builder.Services
            .AddTransient<ParticipantsViewModel>();

        builder.Services
            .AddTransient<ExpensesViewModel>();

        builder.Services
            .AddTransient<ExpenseFormViewModel>();

        builder.Services
            .AddTransient<BalancesViewModel>();

        builder.Services
            .AddTransient<ExpensesOverviewViewModel>();

        builder.Services
            .AddTransient<SettlementsOverviewViewModel>();

        builder.Services
            .AddTransient<StatsViewModel>();

        builder.Services
            .AddTransient<SettingsViewModel>();

        // --------------------
        // Pages
        // --------------------

        builder.Services
            .AddTransient<StartupPage>();

        builder.Services
            .AddTransient<LoginPage>();

        builder.Services
            .AddTransient<RegisterPage>();

        builder.Services
            .AddTransient<MainPage>();

        builder.Services
            .AddTransient<AddTripPage>();

        builder.Services
            .AddTransient<ItineraryPage>();

        builder.Services
            .AddTransient<ChecklistPage>();

        builder.Services
            .AddTransient<TripDetailsPage>();

        builder.Services
            .AddTransient<ParticipantsPage>();

        builder.Services
            .AddTransient<ExpensesPage>();

        builder.Services
            .AddTransient<ExpenseFormPage>();

        builder.Services
            .AddTransient<BalancesPage>();

        builder.Services
            .AddTransient<ExpensesOverviewPage>();

        builder.Services
            .AddTransient<SettlementsOverviewPage>();

        builder.Services
            .AddTransient<StatsPage>();

        builder.Services
            .AddTransient<SettingsPage>();

        builder.Services
            .AddSingleton<AppShell>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        ConfigureFieldChrome();

        return builder.Build();
    }

    private static void ConfigureFieldChrome()
    {
        EntryHandler.Mapper.AppendToMapping("TripSplitField", (handler, view) =>
        {
#if WINDOWS
            handler.PlatformView.BorderThickness = new Microsoft.UI.Xaml.Thickness(0);
            handler.PlatformView.Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Transparent);
            handler.PlatformView.FocusVisualPrimaryThickness = new Microsoft.UI.Xaml.Thickness(0);
            handler.PlatformView.FocusVisualSecondaryThickness = new Microsoft.UI.Xaml.Thickness(0);
#endif
            AttachFieldFocus(view);
        });

        EditorHandler.Mapper.AppendToMapping("TripSplitField", (handler, view) =>
        {
#if WINDOWS
            handler.PlatformView.BorderThickness = new Microsoft.UI.Xaml.Thickness(0);
            handler.PlatformView.Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Transparent);
#endif
            AttachFieldFocus(view);
        });

        PickerHandler.Mapper.AppendToMapping("TripSplitField", (handler, view) =>
        {
#if WINDOWS
            handler.PlatformView.BorderThickness = new Microsoft.UI.Xaml.Thickness(0);
            handler.PlatformView.Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Transparent);
#endif
            AttachFieldFocus(view);
        });

        DatePickerHandler.Mapper.AppendToMapping("TripSplitField", (handler, view) =>
        {
#if WINDOWS
            handler.PlatformView.BorderThickness = new Microsoft.UI.Xaml.Thickness(0);
            handler.PlatformView.Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Transparent);
#endif
            AttachFieldFocus(view);
        });
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<VisualElement, object> FocusWired = new();

    private static void AttachFieldFocus(IElement? element)
    {
        if (element is not VisualElement visual)
            return;

        if (!FocusWired.TryAdd(visual, new object()))
            return;

        visual.Focused += (_, _) => PaintFieldHost(visual, true);
        visual.Unfocused += (_, _) => PaintFieldHost(visual, false);
    }

    private static void PaintFieldHost(VisualElement visual, bool focused)
    {
        Element? current = visual;
        while (current is not null && current is not Border)
            current = current.Parent;

        if (current is not Border border)
            return;

        border.Stroke = focused
            ? Color.FromArgb("#4A914D")
            : Color.FromArgb("#DCE3D9");
    }
}