using System.Windows.Input;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Controls.Shapes;
using TripSplit.Services;

namespace TripSplit.Views;

public partial class TripChrome : ContentView
{
    public static readonly BindableProperty LogoutCommandProperty =
        BindableProperty.Create(
            nameof(LogoutCommand),
            typeof(ICommand),
            typeof(TripChrome));

    public static readonly BindableProperty TripIdProperty =
        BindableProperty.Create(
            nameof(TripId),
            typeof(int),
            typeof(TripChrome),
            0,
            propertyChanged: (bindable, _, _) =>
                ((TripChrome)bindable).UpdateActive());

    public static readonly BindableProperty SectionProperty =
        BindableProperty.Create(
            nameof(Section),
            typeof(string),
            typeof(TripChrome),
            "trips",
            propertyChanged: (bindable, _, _) =>
                ((TripChrome)bindable).PaintNavigation());

    public static readonly BindableProperty TripTitleProperty =
        BindableProperty.Create(
            nameof(TripTitle),
            typeof(string),
            typeof(TripChrome),
            string.Empty,
            propertyChanged: (bindable, _, _) =>
                ((TripChrome)bindable).UpdateActive());

    private static readonly (string Id, string Title, string Icon, string Route)[] Sections =
    {
        ("trips", "Подорожі", "plane", "//MainPage"),
        ("expenses", "Витрати", "receipt", "//ExpensesOverview"),
        ("settlements", "Розрахунки", "wallet", "//SettlementsOverview"),
        ("stats", "Статистика", "chart", "//Stats"),
        ("settings", "Налаштування", "settings", "//Settings")
    };

    private VisualElement? _sidebar;
    private Grid? _mainColumn;
    private Border? _surface;
    private Border? _active;
    private Label? _activeTitle;
    private VerticalStackLayout? _navHost;
    private Grid? _bottomNav;
    private bool _wired;

    public string Section
    {
        get => (string)GetValue(SectionProperty);
        set => SetValue(SectionProperty, value);
    }

    public ICommand? LogoutCommand
    {
        get => (ICommand?)GetValue(LogoutCommandProperty);
        set => SetValue(LogoutCommandProperty, value);
    }

    public int TripId
    {
        get => (int)GetValue(TripIdProperty);
        set => SetValue(TripIdProperty, value);
    }

    public string TripTitle
    {
        get => (string)GetValue(TripTitleProperty);
        set => SetValue(TripTitleProperty, value);
    }

    public TripChrome()
    {
        InitializeComponent();
        Loaded += async (_, _) =>
        {
            Cache();
            UpdateChrome();
            UpdateActive();
            await LoadAccountAsync();
        };
        SizeChanged += (_, _) => UpdateChrome();
    }

    private void Cache()
    {
        _sidebar = Find(this, "Sidebar");
        _mainColumn = Find(this, "MainColumn") as Grid;
        _surface = Find(this, "Surface") as Border;
        _active = Find(this, "ActiveTrip") as Border;
        _activeTitle = Find(this, "ActiveTripTitle") as Label;
        _navHost = Find(this, "NavHost") as VerticalStackLayout;
        _bottomNav = Find(this, "BottomNav") as Grid;

        if (_wired || _navHost is null || _bottomNav is null)
            return;

        BuildNavigation();

        if (_active is not null)
        {
            var activeTap = new TapGestureRecognizer();
            activeTap.Tapped += async (_, _) =>
            {
                if (TripId <= 0)
                    return;

                await Shell.Current.GoToAsync(
                    $"{nameof(TripDetailsPage)}?tripId={TripId}");
            };
            _active.GestureRecognizers.Add(activeTap);
        }

        if (Find(this, "LogoutButton") is Button logout)
            logout.Clicked += OnLogoutClicked;

        _wired = true;
    }

    private void UpdateChrome()
    {
        if (_sidebar is null || _surface is null)
            Cache();

        if (_sidebar is null || _surface is null || _mainColumn is null)
            return;

        var wide = Width >= ResponsiveLayout.Wide;
        _sidebar.IsVisible = wide;

        if (_bottomNav is not null)
            _bottomNav.IsVisible = !wide;

        if (_mainColumn.RowDefinitions.Count > 2)
        {
            _mainColumn.RowDefinitions[2].Height = wide
                ? new GridLength(0)
                : GridLength.Auto;
        }

        if (Find(this, "ChromeRoot") is Grid root &&
            root.ColumnDefinitions.Count > 0)
        {
            root.ColumnDefinitions[0].Width = wide
                ? new GridLength(220)
                : new GridLength(0);
        }

        if (Find(this, "MobileBrand") is VisualElement mobileBrand)
            mobileBrand.IsVisible = !wide;

        if (Find(this, "Topbar") is Grid topbar)
        {
            var showTopbar = !wide;
            topbar.IsVisible = showTopbar;
            topbar.HeightRequest = showTopbar ? 56 : 0;
            topbar.Padding = new Thickness(16, 0);
        }

        Grid.SetColumn(_mainColumn, wide ? 1 : 0);
        Grid.SetColumnSpan(_mainColumn, wide ? 1 : 2);

        _surface.Margin = 0;
        _surface.StrokeThickness = 0;
        _surface.BackgroundColor = Colors.Transparent;
        PaintNavigation();
    }

    private void BuildNavigation()
    {
        if (_navHost is null || _bottomNav is null)
            return;

        _navHost.Children.Clear();
        _bottomNav.Children.Clear();

        for (var index = 0; index < Sections.Length; index++)
        {
            var section = Sections[index];
            var sidebarItem = CreateSidebarItem(section.Id, section.Icon, section.Title, section.Route);
            _navHost.Children.Add(sidebarItem);

            var bottomItem = CreateBottomItem(section.Id, section.Icon, section.Title, section.Route);
            Grid.SetColumn(bottomItem, index);
            _bottomNav.Children.Add(bottomItem);
        }

        PaintNavigation();
    }

    private Grid CreateSidebarItem(
        string id,
        string icon,
        string title,
        string route)
    {
        var marker = new BoxView
        {
            WidthRequest = 0,
            IsVisible = false,
            Color = Colors.Transparent,
            StyleId = "nav-marker-" + id
        };

        var content = new HorizontalStackLayout
        {
            Spacing = 12,
            Children =
            {
                new LineIcon
                {
                    Name = icon,
                    WidthRequest = 18,
                    HeightRequest = 18,
                    VerticalOptions = LayoutOptions.Center,
                    StyleId = "nav-icon-" + id
                },
                new Label
                {
                    Text = title,
                    FontFamily = "OpenSansSemibold",
                    FontSize = 14,
                    VerticalOptions = LayoutOptions.Center,
                    StyleId = "nav-label-" + id
                }
            }
        };

        var pill = new Border
        {
            StyleId = "nav-pill-" + id,
            StrokeThickness = 0,
            BackgroundColor = Colors.Transparent,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Padding = new Thickness(12, 0),
            HeightRequest = 44,
            Content = content
        };

        var item = new Grid
        {
            HeightRequest = 44,
            StyleId = "nav-" + id
        };
        item.Add(marker);
        item.Add(pill);

        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) =>
            await OpenSectionAsync(route);
        item.GestureRecognizers.Add(tap);
        return item;
    }

    private VerticalStackLayout CreateBottomItem(
        string id,
        string icon,
        string title,
        string route)
    {
        var item = new VerticalStackLayout
        {
            Spacing = 2,
            HorizontalOptions = LayoutOptions.Center,
            Padding = new Thickness(0, 4),
            StyleId = "bottom-" + id,
            Children =
            {
                new LineIcon
                {
                    Name = icon,
                    WidthRequest = 20,
                    HeightRequest = 20,
                    HorizontalOptions = LayoutOptions.Center,
                    StyleId = "bottom-icon-" + id
                },
                new Label
                {
                    Text = title,
                    FontSize = 10,
                    FontFamily = "OpenSansSemibold",
                    HorizontalTextAlignment = TextAlignment.Center,
                    StyleId = "bottom-label-" + id
                }
            }
        };

        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) =>
            await OpenSectionAsync(route);
        item.GestureRecognizers.Add(tap);
        return item;
    }

    private static async Task OpenSectionAsync(string route)
    {
        if (Shell.Current is null)
            return;

        try
        {
            await Shell.Current.GoToAsync(route);
        }
        catch (Exception)
        {
            // Tapping the section that is already open is a no-op.
        }
    }

    private void PaintNavigation()
    {
        var active = string.IsNullOrWhiteSpace(Section)
            ? "trips"
            : Section;

        var activeColor = Colors.White;
        var idleColor = Color.FromArgb("#757D75");
        var bottomActive = Color.FromArgb("#4A914D");

        foreach (var section in Sections)
        {
            var selected = section.Id == active;
            if (Find(this, "nav-pill-" + section.Id) is Border pill)
                pill.BackgroundColor = selected
                    ? Color.FromArgb("#4A914D")
                    : Colors.Transparent;

            if (Find(this, "nav-label-" + section.Id) is Label label)
                label.TextColor = selected ? activeColor : idleColor;

            if (Find(this, "nav-icon-" + section.Id) is LineIcon icon)
                icon.IconColor = selected ? activeColor : idleColor;

            if (Find(this, "bottom-label-" + section.Id) is Label bottomLabel)
                bottomLabel.TextColor = selected ? bottomActive : idleColor;

            if (Find(this, "bottom-icon-" + section.Id) is LineIcon bottomIcon)
                bottomIcon.IconColor = selected ? bottomActive : idleColor;
        }
    }

    private async Task LoadAccountAsync()
    {
        try
        {
            var services = IPlatformApplication.Current?.Services;
            if (services is null)
                return;

            var auth = services.GetRequiredService<AuthService>();
            var name = await auth.GetDisplayNameAsync();
            var email = await auth.GetEmailAsync();
            var initial = UiFormat.Initial(
                string.IsNullOrWhiteSpace(name) ? email : name);

            if (Find(this, "UserName") is Label userName)
                userName.Text = string.IsNullOrWhiteSpace(name) ? "Акаунт" : name;

            if (Find(this, "UserEmail") is Label userEmail)
                userEmail.Text = email ?? string.Empty;

            if (Find(this, "UserInitial") is Label userInitial)
                userInitial.Text = initial;
        }
        catch (Exception)
        {
            // The shell still works if the stored profile cannot be read.
        }
    }

    private void UpdateActive()
    {
        if (_active is null)
            return;

        _active.IsVisible = TripId > 0;

        if (_activeTitle is not null)
        {
            _activeTitle.Text = string.IsNullOrWhiteSpace(TripTitle)
                ? "Поточна подорож"
                : TripTitle;
        }
    }

    private async void OnLogoutClicked(object? sender, EventArgs e)
    {
        if (LogoutCommand?.CanExecute(null) == true)
        {
            LogoutCommand.Execute(null);
            return;
        }

        var confirmed = await Shell.Current.DisplayAlertAsync(
            "Вийти з акаунта?",
            "Ви дійсно хочете вийти?",
            "Вийти",
            "Скасувати");

        if (!confirmed)
            return;

        var services = IPlatformApplication.Current?.Services;

        if (services is null)
            return;

        await services
            .GetRequiredService<AuthService>()
            .LogoutAsync();

        services
            .GetRequiredService<AppNavigationService>()
            .ShowLogin();
    }

    private static VisualElement? Find(Element root, string styleId)
    {
        if (root is VisualElement visual &&
            visual.StyleId == styleId)
            return visual;

        if (root is not IVisualTreeElement tree)
            return null;

        foreach (var child in tree.GetVisualChildren())
        {
            if (child is not Element element)
                continue;

            var found = Find(element, styleId);

            if (found is not null)
                return found;
        }

        return null;
    }
}
