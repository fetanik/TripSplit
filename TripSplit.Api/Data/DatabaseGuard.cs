using Npgsql;

namespace TripSplit.Api.Data;

public static class DatabaseGuard
{
    public const string ExpectedDatabase = "tripsplit_v2";

    public const string ForbiddenDatabase = "tripsplit_db";

    public static void EnsureExperimentalDatabase(string connectionString)
    {
        var database = new NpgsqlConnectionStringBuilder(connectionString)
            .Database
            ?.Trim() ?? string.Empty;

        if (string.Equals(
                database,
                ForbiddenDatabase,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "TripSplit 2.0 відмовився працювати з базою tripsplit_db. " +
                "Потрібна окрема база tripsplit_v2 у User Secrets цієї копії.");
        }

        if (!string.Equals(
                database,
                ExpectedDatabase,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "TripSplit 2.0 очікує базу tripsplit_v2. " +
                "Ім’я бази в рядку підключення інше, тому запуск зупинено.");
        }
    }
}
