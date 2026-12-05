using System.Globalization;

namespace TripSplit.Services;

public static class UiFormat
{
    private static readonly CultureInfo Ukrainian =
        CultureInfo.GetCultureInfo("uk-UA");

    public static string Money(decimal amount) =>
        $"{amount.ToString("N2", Ukrainian)} грн";

    public static string Date(DateOnly date) =>
        date.ToString("dd.MM.yyyy", Ukrainian);

    public static string DateRange(
        DateOnly start,
        DateOnly end)
    {
        if (start.Year == end.Year)
        {
            return
                $"{start.ToString("d MMM", Ukrainian)} – " +
                $"{end.ToString("d MMM yyyy", Ukrainian)}";
        }

        return
            $"{start.ToString("dd.MM.yyyy", Ukrainian)} – " +
            $"{end.ToString("dd.MM.yyyy", Ukrainian)}";
    }

    public static string Trips(int count)
    {
        var absolute = Math.Abs(count);
        var lastTwo = absolute % 100;
        var last = absolute % 10;

        if (lastTwo is >= 11 and <= 14)
            return $"{count} подорожей";

        if (last == 1)
            return $"{count} подорож";

        if (last is >= 2 and <= 4)
            return $"{count} подорожі";

        return $"{count} подорожей";
    }

    public static string People(int count)
    {
        var absolute = Math.Abs(count);
        var lastTwo = absolute % 100;
        var last = absolute % 10;

        if (lastTwo is >= 11 and <= 14)
            return $"{count} учасників";

        if (last == 1)
            return $"{count} учасник";

        if (last is >= 2 and <= 4)
            return $"{count} учасники";

        return $"{count} учасників";
    }

    public static string Initial(string? name)
    {
        var trimmed = name?.Trim();

        if (string.IsNullOrEmpty(trimmed))
            return "?";

        return char.ToUpper(
            trimmed[0],
            Ukrainian).ToString();
    }
}
