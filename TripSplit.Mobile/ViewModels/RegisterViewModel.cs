using System.Windows.Input;
using TripSplit.Services;

namespace TripSplit.ViewModels;

public class RegisterViewModel : BaseViewModel
{
    private readonly AuthService _authService;

    private readonly AppNavigationService
        _navigationService;

    private string _displayName = string.Empty;
    private string _email = string.Empty;
    private string _password = string.Empty;
    private string _confirmPassword = string.Empty;

    public string DisplayName
    {
        get => _displayName;

        set => SetProperty(
            ref _displayName,
            value);
    }

    public string Email
    {
        get => _email;

        set => SetProperty(
            ref _email,
            value);
    }

    public string Password
    {
        get => _password;

        set => SetProperty(
            ref _password,
            value);
    }

    public string ConfirmPassword
    {
        get => _confirmPassword;

        set => SetProperty(
            ref _confirmPassword,
            value);
    }

    public bool CanSubmit => !IsBusy;

    public ICommand RegisterCommand { get; }

    public ICommand BackToLoginCommand { get; }

    public RegisterViewModel(
        AuthService authService,
        AppNavigationService navigationService)
    {
        _authService =
            authService;

        _navigationService =
            navigationService;

        RegisterCommand =
            new Command(
                async () =>
                    await RegisterAsync());

        BackToLoginCommand =
            new Command(
                async () =>
                    await _navigationService
                        .GoBackAsync());
    }

    private async Task RegisterAsync()
    {
        if (IsBusy)
            return;

        var displayName =
            DisplayName?.Trim()
            ?? string.Empty;

        var email =
            Email?.Trim()
            ?? string.Empty;

        var password =
            Password ?? string.Empty;

        IsBusy = true;
        OnPropertyChanged(nameof(CanSubmit));

        try
        {
            if (string.IsNullOrWhiteSpace(displayName))
            {
                await ShowErrorAsync("Введіть ім’я.");
                return;
            }

            if (!IsValidEmail(email))
            {
                await ShowErrorAsync(
                    "Введіть електронну пошту у правильному форматі.");
                return;
            }

            if (password.Length < 6 ||
                !password.Any(char.IsDigit) ||
                !password.Any(char.IsLower))
            {
                await ShowErrorAsync(
                    "Пароль має містити щонайменше 6 символів, одну малу літеру та одну цифру.");
                return;
            }

            if (password != ConfirmPassword)
            {
                await ShowErrorAsync(
                    "Пароль і підтвердження не збігаються.");
                return;
            }

            var result =
                await _authService.RegisterAsync(
                    displayName,
                    email,
                    password);

            await _authService
                .SaveSessionAsync(result);

            Password = string.Empty;
            ConfirmPassword = string.Empty;

            await _navigationService
                .ShowAuthenticatedAppAsync();
        }
        catch (Exception ex)
        {
            await ShowErrorAsync(
                UiErrors.ForUser(
                    ex,
                    "Не вдалося зареєструватися. Спробуйте ще раз."),
                "Не вдалося зареєструватися");
        }
        finally
        {
            IsBusy = false;
            OnPropertyChanged(nameof(CanSubmit));
        }
    }

    private static bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email) ||
            email.Length > 200 ||
            email.Contains(' '))
        {
            return false;
        }

        try
        {
            var address = new System.Net.Mail.MailAddress(email);
            return address.Address.Equals(
                       email,
                       StringComparison.OrdinalIgnoreCase) &&
                   address.Host.Contains('.', StringComparison.Ordinal);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static async Task ShowErrorAsync(
        string message,
        string title = "Помилка")
    {
        await Application.Current!
            .Windows[0]
            .Page!
            .DisplayAlertAsync(
                title,
                message,
                "OK");
    }
}