using TripSplit.Services;

namespace TripSplit.Models;

public class Trip
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Destination { get; set; } = string.Empty;

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public string? CoverImagePath { get; set; }

    public decimal? Budget { get; set; }

    public int AccentIndex =>
        Math.Abs(Id) % 4;

    public string CoverImage
    {
        get
        {
            if (IsUploadedCover(CoverImagePath))
            {
                return TripApiService.BaseAddress.TrimEnd('/') +
                       CoverImagePath;
            }

            var place = $"{Name} {Destination}".ToLowerInvariant();
            if (place.Contains("карпат") ||
                place.Contains("альп") ||
                place.Contains("яремче") ||
                place.Contains("буковель") ||
                place.Contains("австр") ||
                place.Contains("гір"))
                return "cover_mountains.jpg";

            if (place.Contains("море") ||
                place.Contains("хорват") ||
                place.Contains("дубровник") ||
                place.Contains("sea"))
                return "cover_sea.jpg";

            if (place.Contains("львів") ||
                place.Contains("рим") ||
                place.Contains("будапешт") ||
                place.Contains("місто"))
                return "cover_city.jpg";

            return AccentIndex switch
            {
                0 => "cover_mountains.jpg",
                1 => "cover_sea.jpg",
                2 => "cover_city.jpg",
                _ => "cover_road.jpg"
            };
        }
    }

    private static bool IsUploadedCover(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return false;

        return path.StartsWith(
                   "/uploads/trips/",
                   StringComparison.Ordinal) &&
               !path.Contains("..", StringComparison.Ordinal) &&
               !path.Contains('\\');
    }

    public string DateRangeText =>
        UiFormat.DateRange(StartDate, EndDate);

    public string BudgetLabel =>
        Budget is decimal amount
            ? UiFormat.Money(amount)
            : "Без бюджету";

    public string StatusText
    {
        get
        {
            var today =
                DateOnly.FromDateTime(DateTime.Today);

            if (today < StartDate)
                return "Запланована";

            if (today > EndDate)
                return "Завершена";

            return "Триває";
        }
    }
}