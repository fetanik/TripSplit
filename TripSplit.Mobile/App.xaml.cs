using Microsoft.Extensions.DependencyInjection;
using TripSplit.Views;

namespace TripSplit;

public partial class App : Application
{
    private readonly StartupPage _startupPage;

    public App(
        IServiceProvider serviceProvider)
    {
        InitializeComponent();
        UserAppTheme = AppTheme.Light;

        _startupPage =
            serviceProvider
                .GetRequiredService<StartupPage>();
    }

    protected override Window CreateWindow(
        IActivationState? activationState)
    {
        return new Window(
            _startupPage);
    }
}
