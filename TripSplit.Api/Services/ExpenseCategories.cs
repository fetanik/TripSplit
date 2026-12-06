namespace TripSplit.Api.Services;

public static class ExpenseCategories
{
    public static readonly string[] All =
    [
        "Проживання",
        "Транспорт",
        "Харчування",
        "Розваги",
        "Покупки",
        "Екскурсії",
        "Інше"
    ];

    public static string Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "Інше";

        var match = All.FirstOrDefault(item =>
            string.Equals(
                item,
                value.Trim(),
                StringComparison.OrdinalIgnoreCase));

        return match ?? "Інше";
    }
}
