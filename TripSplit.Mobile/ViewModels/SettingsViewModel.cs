using System.Windows.Input;
using TripSplit.Services;

namespace TripSplit.ViewModels;

public class SettingsViewModel : BaseViewModel
{
    private readonly AuthService _authService;
    private readonly AppNavigationService _navigationService;

    private string _displayName = string.Empty;
    private string _email = string.Empty;
    private string _draftName = string.Empty;
    private string _draftEmail = string.Empty;
    private bool _isEditing;

    public string DisplayName
    {
        get => _displayName;
        set
        {
            if (SetProperty(ref _displayName, value))
                OnPropertyChanged(nameof(Initial));
        }
    }

    public string Email
    {
        get => _email;
        set => SetProperty(ref _email, value);
    }

    public string DraftName
    {
        get => _draftName;
        set => SetProperty(ref _draftName, value);
    }

    public string DraftEmail
    {
        get => _draftEmail;
        set => SetProperty(ref _draftEmail, value);
    }

    public bool IsEditing
    {
        get => _isEditing;
        set
        {
            if (SetProperty(ref _isEditing, value))
                OnPropertyChanged(nameof(IsViewing));
        }
    }

    public bool IsViewing => !IsEditing;

    public string Initial =>
        UiFormat.Initial(DisplayName);

    public string VersionText =>
        AppInfo.VersionString;

    public ICommand BeginEditCommand { get; }

    public ICommand CancelEditCommand { get; }

    public ICommand SaveProfileCommand { get; }

    public ICommand LogoutCommand { get; }

    public SettingsViewModel(
        AuthService authService,
        AppNavigationService navigationService)
    {
        _authService = authService;
        _navigationService = navigationService;

        BeginEditCommand = new Command(() =>
        {
            DraftName = DisplayName;
            DraftEmail = Email;
            IsEditing = true;
        });

        CancelEditCommand = new Command(() =>
        {
            IsEditing = false;
        });

        SaveProfileCommand = new Command(
            async () => await SaveAsync());

        LogoutCommand = new Command(async () =>
        {
            var confirmed = await Shell.Current.DisplayAlertAsync(
                "Вийти з акаунта?",
                "Ви дійсно хочете вийти?",
                "Вийти",
                "Скасувати");

            if (!confirmed)
                return;

            await _authService.LogoutAsync();
            _navigationService.ShowLogin();
        });
    }

    public async Task LoadAsync()
    {
        if (IsEditing || IsBusy)
            return;

        try
        {
            var profile = await _authService.GetProfileAsync();
            await ApplyProfileAsync(
                profile.DisplayName,
                profile.Email);
        }
        catch
        {
            DisplayName = await _authService.GetDisplayNameAsync();
            Email = await _authService.GetEmailAsync();
        }
    }

    private async Task SaveAsync()
    {
        if (IsBusy)
            return;

        var name = DraftName?.Trim() ?? string.Empty;
        var email = DraftEmail?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(name) ||
            string.IsNullOrWhiteSpace(email) ||
            !email.Contains('@'))
        {
            await Shell.Current.DisplayAlertAsync(
                "Профіль",
                "Введіть ім'я та коректну електронну адресу.",
                "OK");
            return;
        }

        try
        {
            IsBusy = true;

            var profile = await _authService.UpdateProfileAsync(
                name,
                email);

            await ApplyProfileAsync(
                profile.DisplayName,
                profile.Email);

            IsEditing = false;
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync(
                "Профіль",
                UiErrors.ForUser(ex, "Не вдалося зберегти профіль."),
                "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ApplyProfileAsync(
        string displayName,
        string email)
    {
        DisplayName = displayName;
        Email = email;

        await _authService.UpdateStoredProfileAsync(
            displayName,
            email);
    }
}
