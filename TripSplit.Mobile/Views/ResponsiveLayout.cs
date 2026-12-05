namespace TripSplit.Views;

public static class ResponsiveLayout
{
    public const double Wide = 760;

    public const double Expanded = 1120;

    public static bool IsWide(double width) =>
        width >= Wide;

    public static double MainWidth(double pageWidth)
    {
        if (pageWidth <= 0 || double.IsNaN(pageWidth))
            return 0;

        if (!IsWide(pageWidth))
            return Math.Max(280, pageWidth - 32);

        return Math.Max(
            320,
            pageWidth - 248 - 48);
    }

    public static double Apply(
        VisualElement stateTarget,
        View host,
        double availableWidth,
        double maxWidth)
    {
        if (availableWidth <= 0 || double.IsNaN(availableWidth))
            return 0;

        var inset = availableWidth >= Wide
            ? 48
            : 32;

        var hostWidth = Math.Max(
            280,
            Math.Min(availableWidth - inset, maxWidth));

        host.WidthRequest = hostWidth;
        host.HorizontalOptions = LayoutOptions.Center;

        return hostWidth;
    }
}
