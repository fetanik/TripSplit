namespace TripSplit.Api.Services;

public static class PaymentLinks
{
    public const int MaxLength = 1000;

    public static bool TryNormalize(
        string? value,
        out string? normalized,
        out string? error)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            normalized = null;
            error = null;
            return true;
        }

        var trimmed = value.Trim();

        if (trimmed.Length > MaxLength)
        {
            normalized = null;
            error = "Посилання для оплати занадто довге.";
            return false;
        }

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) ||
            !string.Equals(
                uri.Scheme,
                Uri.UriSchemeHttps,
                StringComparison.OrdinalIgnoreCase))
        {
            normalized = null;
            error =
                "Посилання для оплати має бути абсолютним https-адресом.";
            return false;
        }

        normalized = trimmed;
        error = null;
        return true;
    }
}
