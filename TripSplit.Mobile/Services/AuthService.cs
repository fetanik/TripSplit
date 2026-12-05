using System.Net.Http.Headers;
using System.Net.Http.Json;
using TripSplit.Models;

namespace TripSplit.Services;

public class AuthService
{
    private const string TokenKey = "v2_auth_token";
    private const string UserIdKey = "v2_auth_user_id";
    private const string DisplayNameKey = "v2_auth_display_name";
    private const string EmailKey = "v2_auth_email";

    private readonly HttpClient _httpClient;

    public AuthService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<AuthResponse> RegisterAsync(
        string displayName,
        string email,
        string password)
    {
        var request = new RegisterRequest
        {
            DisplayName = displayName,
            Email = email,
            Password = password
        };

        var response =
            await _httpClient.PostAsJsonAsync(
                "api/auth/register",
                request);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                await ReadErrorAsync(
                    response,
                    "Не вдалося зареєструватися."));
        }

        var result =
            await response.Content
                .ReadFromJsonAsync<AuthResponse>();

        if (result is null ||
            string.IsNullOrWhiteSpace(result.Token))
        {
            throw new InvalidOperationException(
                "Сервер не повернув дані авторизації.");
        }

        return result;
    }

    public async Task<AuthResponse> LoginAsync(
        string email,
        string password)
    {
        var request = new LoginRequest
        {
            Email = email,
            Password = password
        };

        var response =
            await _httpClient.PostAsJsonAsync(
                "api/auth/login",
                request);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                await ReadErrorAsync(
                    response,
                    "Неправильна електронна адреса або пароль."));
        }

        var result =
            await response.Content
                .ReadFromJsonAsync<AuthResponse>();

        if (result is null ||
            string.IsNullOrWhiteSpace(result.Token))
        {
            throw new InvalidOperationException(
                "Сервер не повернув дані авторизації.");
        }

        return result;
    }

    public async Task SaveSessionAsync(
        AuthResponse response)
    {
        await SecureStorage.Default.SetAsync(
            TokenKey,
            response.Token);

        await SecureStorage.Default.SetAsync(
            UserIdKey,
            response.UserId);

        await SecureStorage.Default.SetAsync(
            DisplayNameKey,
            response.DisplayName);

        await SecureStorage.Default.SetAsync(
            EmailKey,
            response.Email);
    }

    public async Task<string?> GetTokenAsync()
    {
        try
        {
            return await SecureStorage.Default
                .GetAsync(TokenKey);
        }
        catch
        {
            return null;
        }
    }

    public async Task<string> GetDisplayNameAsync()
    {
        try
        {
            return await SecureStorage.Default
                .GetAsync(DisplayNameKey)
                ?? string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }

    public async Task<string> GetEmailAsync()
    {
        try
        {
            return await SecureStorage.Default
                .GetAsync(EmailKey)
                ?? string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }

    public async Task UpdateStoredProfileAsync(
        string displayName,
        string email)
    {
        await SecureStorage.Default.SetAsync(
            DisplayNameKey,
            displayName);

        await SecureStorage.Default.SetAsync(
            EmailKey,
            email);
    }

    public async Task<ProfileResponse> GetProfileAsync()
    {
        await PrepareAuthorizationAsync();

        var response =
            await _httpClient.GetAsync("api/profile");

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(
                await ReadErrorAsync(
                    response,
                    "Не вдалося завантажити профіль."));

        var profile =
            await response.Content
                .ReadFromJsonAsync<ProfileResponse>();

        return profile ??
               throw new InvalidOperationException(
                   "Сервер не повернув профіль.");
    }

    public async Task<ProfileResponse> UpdateProfileAsync(
        string displayName,
        string email)
    {
        await PrepareAuthorizationAsync();

        var response =
            await _httpClient.PutAsJsonAsync(
                "api/profile",
                new UpdateProfileRequest
                {
                    DisplayName = displayName,
                    Email = email
                });

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(
                await ReadErrorAsync(
                    response,
                    "Не вдалося зберегти профіль."));

        var profile =
            await response.Content
                .ReadFromJsonAsync<ProfileResponse>();

        return profile ??
               throw new InvalidOperationException(
                   "Сервер не повернув профіль.");
    }

    private async Task PrepareAuthorizationAsync()
    {
        var token = await GetTokenAsync();

        _httpClient.DefaultRequestHeaders.Authorization =
            string.IsNullOrWhiteSpace(token)
                ? null
                : new AuthenticationHeaderValue(
                    "Bearer",
                    token);
    }

    private static async Task<string> ReadErrorAsync(
        HttpResponseMessage response,
        string fallback)
    {
        var message =
            await response.Content.ReadAsStringAsync();

        message = message.Trim();

        if (message.StartsWith('"'))
        {
            try
            {
                var text =
                    System.Text.Json.JsonSerializer
                        .Deserialize<string>(message);

                if (!string.IsNullOrWhiteSpace(text))
                    message = text.Trim();
            }
            catch (System.Text.Json.JsonException)
            {
                message = message.Trim('"');
            }
        }

        return string.IsNullOrWhiteSpace(message)
            ? fallback
            : message;
    }

    public async Task<bool> IsAuthenticatedAsync()
    {
        var token =
            await GetTokenAsync();

        return !string.IsNullOrWhiteSpace(token);
    }

    public Task LogoutAsync()
    {
        SecureStorage.Default.Remove(TokenKey);
        SecureStorage.Default.Remove(UserIdKey);
        SecureStorage.Default.Remove(DisplayNameKey);
        SecureStorage.Default.Remove(EmailKey);

        return Task.CompletedTask;
    }
}