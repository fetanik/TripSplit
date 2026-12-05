using System.Diagnostics;

namespace TripSplit.Services;

public static class UiErrors
{
    public const string Offline =
        "Не вдалося підключитися до сервера. Перевірте з’єднання та спробуйте ще раз.";

    public static string ForUser(Exception exception, string fallback)
    {
        Debug.WriteLine(exception);

        if (IsNetwork(exception))
            return Offline;

        var message = exception.Message?.Trim() ?? string.Empty;

        if (IsUserText(message))
            return message;

        return fallback;
    }

    private static bool IsNetwork(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is HttpRequestException or TimeoutException or TaskCanceledException)
                return true;

            var text = current.Message ?? string.Empty;

            if (text.Contains("No connection", StringComparison.OrdinalIgnoreCase) ||
                text.Contains("connection", StringComparison.OrdinalIgnoreCase) ||
                text.Contains("timed out", StringComparison.OrdinalIgnoreCase) ||
                text.Contains("host", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsUserText(string message)
    {
        if (string.IsNullOrWhiteSpace(message) || message.Length > 240)
            return false;

        if (message.Contains("Exception", StringComparison.OrdinalIgnoreCase) ||
            message.Contains("http", StringComparison.OrdinalIgnoreCase) ||
            message.Contains("://", StringComparison.Ordinal))
        {
            return false;
        }

        foreach (var character in message)
        {
            if (character is >= 'А' and <= 'я' or 'І' or 'і' or 'Ї' or 'ї' or 'Є' or 'є' or 'Ґ' or 'ґ')
                return true;
        }

        return false;
    }
}
