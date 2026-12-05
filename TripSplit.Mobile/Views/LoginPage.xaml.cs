using TripSplit.ViewModels;

namespace TripSplit.Views;

public partial class LoginPage : ContentPage
{
    public static readonly BindableProperty HidePasswordProperty =
        BindableProperty.Create(
            nameof(HidePassword),
            typeof(bool),
            typeof(LoginPage),
            true);

    public bool HidePassword
    {
        get => (bool)GetValue(HidePasswordProperty);
        set => SetValue(HidePasswordProperty, value);
    }

    public LoginPage(LoginViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        SizeChanged += (_, _) => UpdateLayout();
    }

    private void UpdateLayout()
    {
        var wide = Width >= ResponsiveLayout.Wide;
        VisualSide.IsVisible = wide;
        VisualColumn.Width = wide ? GridLength.Star : new GridLength(0);
        MobileLogo.IsVisible = !wide;
        AuthTitle.FontSize = wide ? 32 : 28;
    }

    private void OnTogglePassword(object? sender, TappedEventArgs e)
    {
        HidePassword = !HidePassword;
        PasswordIcon.Name = HidePassword ? "eye" : "eye-off";
    }
}
