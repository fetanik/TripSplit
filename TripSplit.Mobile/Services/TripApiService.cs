using System.Net.Http.Headers;
using System.Net.Http.Json;
using TripSplit.Models;

namespace TripSplit.Services;

public class TripApiService
{
    public const string BaseAddress =
        "http://localhost:5270/";

    private readonly HttpClient _httpClient;
    private readonly AuthService _authService;

    public TripApiService(
        HttpClient httpClient,
        AuthService authService)
    {
        _httpClient = httpClient;
        _authService = authService;
    }

    private async Task PrepareAuthorizationAsync()
    {
        var token =
            await _authService.GetTokenAsync();

        if (string.IsNullOrWhiteSpace(token))
        {
            _httpClient.DefaultRequestHeaders.Authorization =
                null;

            return;
        }

        _httpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                token);
    }

    // --------------------
    // Trips
    // --------------------

    public async Task<List<Trip>> GetTripsAsync()
    {
        await PrepareAuthorizationAsync();

        var trips =
            await _httpClient
                .GetFromJsonAsync<List<Trip>>(
                    "api/trips");

        return trips ?? new List<Trip>();
    }

    public async Task<Trip?> GetTripAsync(
        int id)
    {
        await PrepareAuthorizationAsync();

        return await _httpClient
            .GetFromJsonAsync<Trip>(
                $"api/trips/{id}");
    }

    public async Task<Trip?> CreateTripAsync(
        Trip trip)
    {
        await PrepareAuthorizationAsync();

        var response =
            await _httpClient.PostAsJsonAsync(
                "api/trips",
                trip);

        response.EnsureSuccessStatusCode();

        return await response.Content
            .ReadFromJsonAsync<Trip>();
    }

    public async Task UpdateTripAsync(Trip trip)
    {
        await PrepareAuthorizationAsync();

        var response = await _httpClient.PutAsJsonAsync(
            $"api/trips/{trip.Id}",
            trip);

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(
                await ReadErrorAsync(
                    response,
                    "Не вдалося зберегти подорож."));
    }

    public async Task<Trip?> UploadCoverAsync(
        int tripId,
        Stream content,
        string fileName,
        string? contentType)
    {
        await PrepareAuthorizationAsync();

        using var form = new MultipartFormDataContent();
        var streamContent = new StreamContent(content);

        if (!string.IsNullOrWhiteSpace(contentType))
        {
            streamContent.Headers.ContentType =
                new MediaTypeHeaderValue(contentType);
        }

        form.Add(
            streamContent,
            "file",
            string.IsNullOrWhiteSpace(fileName)
                ? "cover.jpg"
                : Path.GetFileName(fileName));

        var response = await _httpClient.PostAsync(
            $"api/trips/{tripId}/cover",
            form);

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(
                await ReadErrorAsync(response));

        return await response.Content
            .ReadFromJsonAsync<Trip>();
    }

    public async Task<Trip?> DeleteCoverAsync(int tripId)
    {
        await PrepareAuthorizationAsync();

        var response = await _httpClient.DeleteAsync(
            $"api/trips/{tripId}/cover");

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(
                await ReadErrorAsync(response));

        return await response.Content
            .ReadFromJsonAsync<Trip>();
    }

    private static async Task<string> ReadErrorAsync(
        HttpResponseMessage response,
        string fallback = "Не вдалося оновити обкладинку.")
    {
        var message =
            await response.Content.ReadAsStringAsync();

        message = message.Trim().Trim('"');

        return string.IsNullOrWhiteSpace(message)
            ? fallback
            : message;
    }

    // --------------------
    // Participants
    // --------------------

    public async Task<List<Participant>>
        GetParticipantsAsync(
            int tripId)
    {
        await PrepareAuthorizationAsync();

        var participants =
            await _httpClient
                .GetFromJsonAsync<List<Participant>>(
                    $"api/trips/{tripId}/participants");

        return participants ??
               new List<Participant>();
    }

    public async Task<Participant?>
        CreateParticipantAsync(
            int tripId,
            Participant participant)
    {
        await PrepareAuthorizationAsync();

        var response =
            await _httpClient.PostAsJsonAsync(
                $"api/trips/{tripId}/participants",
                participant);

        response.EnsureSuccessStatusCode();

        return await response.Content
            .ReadFromJsonAsync<Participant>();
    }

    public async Task<Participant?> UpdateParticipantAsync(
        int tripId,
        Participant participant)
    {
        await PrepareAuthorizationAsync();

        var response = await _httpClient.PutAsJsonAsync(
            $"api/trips/{tripId}/participants/{participant.Id}",
            participant);

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(
                await ReadErrorAsync(
                    response,
                    "Не вдалося зберегти учасника."));

        return await response.Content
            .ReadFromJsonAsync<Participant>();
    }

    public async Task DeleteParticipantAsync(
        int tripId,
        int participantId)
    {
        await PrepareAuthorizationAsync();

        var response =
            await _httpClient.DeleteAsync(
                $"api/trips/{tripId}/participants/{participantId}");

        response.EnsureSuccessStatusCode();
    }

    // --------------------
    // Expenses
    // --------------------

    public async Task<List<Expense>>
        GetExpensesAsync(
            int tripId)
    {
        await PrepareAuthorizationAsync();

        var expenses =
            await _httpClient
                .GetFromJsonAsync<List<Expense>>(
                    $"api/trips/{tripId}/expenses");

        return expenses ??
               new List<Expense>();
    }

    public async Task<Expense?>
        GetExpenseAsync(
            int tripId,
            int expenseId)
    {
        await PrepareAuthorizationAsync();

        return await _httpClient
            .GetFromJsonAsync<Expense>(
                $"api/trips/{tripId}/expenses/{expenseId}");
    }

    public async Task<Expense?>
        CreateExpenseAsync(
            int tripId,
            CreateExpenseRequest request)
    {
        await PrepareAuthorizationAsync();

        var response =
            await _httpClient.PostAsJsonAsync(
                $"api/trips/{tripId}/expenses",
                request);

        response.EnsureSuccessStatusCode();

        return await response.Content
            .ReadFromJsonAsync<Expense>();
    }

    public async Task<Expense?>
        UpdateExpenseAsync(
            int tripId,
            int expenseId,
            CreateExpenseRequest request)
    {
        await PrepareAuthorizationAsync();

        var response =
            await _httpClient.PutAsJsonAsync(
                $"api/trips/{tripId}/expenses/{expenseId}",
                request);

        response.EnsureSuccessStatusCode();

        return await response.Content
            .ReadFromJsonAsync<Expense>();
    }

    public async Task DeleteExpenseAsync(
        int tripId,
        int expenseId)
    {
        await PrepareAuthorizationAsync();

        var response =
            await _httpClient.DeleteAsync(
                $"api/trips/{tripId}/expenses/{expenseId}");

        response.EnsureSuccessStatusCode();
    }

    // --------------------
    // Balances
    // --------------------

    public async Task<List<OwnerExpense>>
        GetOwnerExpensesAsync()
    {
        await PrepareAuthorizationAsync();

        var expenses =
            await _httpClient
                .GetFromJsonAsync<List<OwnerExpense>>(
                    "api/expenses");

        return expenses ?? new List<OwnerExpense>();
    }

    public async Task<List<TripSettlementGroup>>
        GetOwnerSettlementsAsync()
    {
        await PrepareAuthorizationAsync();

        var groups =
            await _httpClient
                .GetFromJsonAsync<List<TripSettlementGroup>>(
                    "api/settlements");

        return groups ?? new List<TripSettlementGroup>();
    }

    public async Task<SettlementPaymentRecord?> CreatePaymentAsync(
        int tripId,
        int fromParticipantId,
        int toParticipantId,
        decimal amount,
        DateTimeOffset paidAt,
        string? note)
    {
        await PrepareAuthorizationAsync();

        var response = await _httpClient.PostAsJsonAsync(
            $"api/trips/{tripId}/payments",
            new
            {
                fromParticipantId,
                toParticipantId,
                amount,
                paidAt,
                note
            });

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(
                await ReadErrorAsync(
                    response,
                    "Не вдалося зберегти переказ."));

        return await response.Content
            .ReadFromJsonAsync<SettlementPaymentRecord>();
    }

    public async Task DeletePaymentAsync(
        int tripId,
        int paymentId)
    {
        await PrepareAuthorizationAsync();

        var response = await _httpClient.DeleteAsync(
            $"api/trips/{tripId}/payments/{paymentId}");

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(
                await ReadErrorAsync(
                    response,
                    "Не вдалося скасувати переказ."));
    }

    public async Task<BalanceResult?>
        GetBalancesAsync(
            int tripId)
    {
        await PrepareAuthorizationAsync();

        return await _httpClient
            .GetFromJsonAsync<BalanceResult>(
                $"api/trips/{tripId}/balances");
    }

    public async Task<TripStats> GetStatsAsync(int? tripId, string? category)
    {
        await PrepareAuthorizationAsync();
        var query = new List<string>();
        if (tripId is int id)
            query.Add($"tripId={id}");
        if (!string.IsNullOrWhiteSpace(category))
            query.Add($"category={Uri.EscapeDataString(category)}");

        var url = query.Count == 0
            ? "api/stats"
            : "api/stats?" + string.Join("&", query);
        var response = await _httpClient.GetAsync(url);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(
                await ReadErrorAsync(response, "Не вдалося завантажити статистику."));

        return await response.Content.ReadFromJsonAsync<TripStats>()
            ?? new TripStats();
    }

    public async Task<BudgetSummary?> GetBudgetAsync(int tripId)
    {
        await PrepareAuthorizationAsync();
        return await _httpClient.GetFromJsonAsync<BudgetSummary>(
            $"api/trips/{tripId}/budget");
    }

    public async Task<SettlementComparison?> GetSettlementComparisonAsync(int tripId)
    {
        await PrepareAuthorizationAsync();
        return await _httpClient.GetFromJsonAsync<SettlementComparison>(
            $"api/trips/{tripId}/settlement-comparison");
    }

    public async Task<string> DownloadReportAsync(int tripId)
    {
        await PrepareAuthorizationAsync();
        var response = await _httpClient.GetAsync($"api/trips/{tripId}/report.csv");
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(
                await ReadErrorAsync(response, "Не вдалося створити звіт."));

        var csv = await response.Content.ReadAsStringAsync();
        var path = Path.Combine(FileSystem.CacheDirectory, $"tripsplit-{tripId}.csv");
        await File.WriteAllTextAsync(path, csv, new System.Text.UTF8Encoding(true));
        return path;
    }

    public async Task<List<TripActivity>> GetActivitiesAsync(int tripId)
    {
        await PrepareAuthorizationAsync();
        return await _httpClient.GetFromJsonAsync<List<TripActivity>>(
            $"api/trips/{tripId}/activities") ?? [];
    }

    public async Task SaveActivityAsync(int tripId, TripActivity activity)
    {
        await PrepareAuthorizationAsync();
        var response = activity.Id == 0
            ? await _httpClient.PostAsJsonAsync($"api/trips/{tripId}/activities", activity)
            : await _httpClient.PutAsJsonAsync($"api/trips/{tripId}/activities/{activity.Id}", activity);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(
                await ReadErrorAsync(response, "Не вдалося зберегти активність."));
    }

    public async Task DeleteActivityAsync(int tripId, int activityId)
    {
        await PrepareAuthorizationAsync();
        var response = await _httpClient.DeleteAsync(
            $"api/trips/{tripId}/activities/{activityId}");
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(
                await ReadErrorAsync(response, "Не вдалося видалити активність."));
    }

    public async Task<List<ChecklistItem>> GetChecklistAsync(int tripId)
    {
        await PrepareAuthorizationAsync();
        return await _httpClient.GetFromJsonAsync<List<ChecklistItem>>(
            $"api/trips/{tripId}/checklist") ?? [];
    }

    public async Task SaveChecklistItemAsync(int tripId, ChecklistItem item)
    {
        await PrepareAuthorizationAsync();
        var response = item.Id == 0
            ? await _httpClient.PostAsJsonAsync($"api/trips/{tripId}/checklist", item)
            : await _httpClient.PutAsJsonAsync($"api/trips/{tripId}/checklist/{item.Id}", item);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(
                await ReadErrorAsync(response, "Не вдалося зберегти пункт."));
    }

    public async Task DeleteChecklistItemAsync(int tripId, int itemId)
    {
        await PrepareAuthorizationAsync();
        var response = await _httpClient.DeleteAsync(
            $"api/trips/{tripId}/checklist/{itemId}");
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(
                await ReadErrorAsync(response, "Не вдалося видалити пункт."));
    }

    public async Task AddChecklistTemplateAsync(int tripId)
    {
        await PrepareAuthorizationAsync();
        var response = await _httpClient.PostAsync(
            $"api/trips/{tripId}/checklist/template",
            null);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(
                await ReadErrorAsync(response, "Не вдалося додати шаблон."));
    }
}