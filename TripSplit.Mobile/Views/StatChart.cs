using Microsoft.Maui.Graphics;
using TripSplit.Models;

namespace TripSplit.Views;

public class StatChart : GraphicsView
{
    public static readonly BindableProperty SeriesProperty =
        BindableProperty.Create(
            nameof(Series),
            typeof(IEnumerable<ChartSlice>),
            typeof(StatChart),
            null,
            propertyChanged: OnSeriesChanged);

    public static readonly BindableProperty KindProperty =
        BindableProperty.Create(
            nameof(Kind),
            typeof(string),
            typeof(StatChart),
            "Columns",
            propertyChanged: (bindable, _, _) =>
            {
                var chart = (StatChart)bindable;
                chart._drawable.Kind = chart.Kind;
                chart.Invalidate();
            });

    private readonly ChartDrawable _drawable = new();

    public StatChart()
    {
        Drawable = _drawable;
        BackgroundColor = Colors.Transparent;
        HeightRequest = 240;
    }

    public IEnumerable<ChartSlice>? Series
    {
        get => (IEnumerable<ChartSlice>?)GetValue(SeriesProperty);
        set => SetValue(SeriesProperty, value);
    }

    public string Kind
    {
        get => (string)GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    private static void OnSeriesChanged(
        BindableObject bindable,
        object? oldValue,
        object? newValue)
    {
        var chart = (StatChart)bindable;
        chart._drawable.Slices = newValue as IEnumerable<ChartSlice>
            ?? [];
        chart._drawable.Kind = chart.Kind;
        chart.Invalidate();
    }

    private sealed class ChartDrawable : IDrawable
    {
        public IEnumerable<ChartSlice> Slices { get; set; } = [];

        public string Kind { get; set; } = "Columns";

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            var slices = Slices
                .Where(slice => slice.Value > 0 || Kind == "Line")
                .ToList();

            if (slices.Count == 0 || dirtyRect.Width < 20 || dirtyRect.Height < 20)
                return;

            canvas.Antialias = true;
            canvas.FontSize = 11;
            canvas.FontColor = Color.FromArgb("#6B7687");

            switch (Kind)
            {
                case "Donut":
                    DrawDonut(canvas, dirtyRect, slices);
                    break;
                case "Line":
                    DrawLine(canvas, dirtyRect, slices);
                    break;
                default:
                    DrawColumns(canvas, dirtyRect, slices);
                    break;
            }
        }

        private static void DrawColumns(
            ICanvas canvas,
            RectF bounds,
            IReadOnlyList<ChartSlice> slices)
        {
            var max = (float)slices.Max(slice => slice.Value);
            if (max <= 0)
                return;

            var plot = new RectF(4, 22, bounds.Width - 8, bounds.Height - 58);
            var gap = 12f;
            var barWidth = Math.Min(
                56f,
                (plot.Width - gap * (slices.Count - 1)) / slices.Count);
            var used = barWidth * slices.Count + gap * (slices.Count - 1);
            var x = plot.Left + (plot.Width - used) / 2f;

            canvas.StrokeColor = Color.FromArgb("#E5E6E3");
            canvas.StrokeSize = 1;
            canvas.DrawLine(plot.Left, plot.Bottom, plot.Right, plot.Bottom);

            for (var i = 0; i < slices.Count; i++)
            {
                var slice = slices[i];
                var height = plot.Height * (float)(slice.Value / (decimal)max);
                var bar = new RectF(x, plot.Bottom - height, barWidth, height);
                canvas.FillColor = Color.FromArgb(slice.ColorHex);
                canvas.FillRoundedRectangle(bar, 8);

                canvas.FontColor = Color.FromArgb("#10213B");
                canvas.FontSize = 11;
                canvas.DrawString(
                    slice.AmountText,
                    x - 8,
                    bar.Top - 18,
                    barWidth + 16,
                    16,
                    HorizontalAlignment.Center,
                    VerticalAlignment.Center);

                canvas.FontColor = Color.FromArgb("#6B7687");
                canvas.DrawString(
                    Fit(slice.Label, 14),
                    x - 6,
                    plot.Bottom + 6,
                    barWidth + 12,
                    28,
                    HorizontalAlignment.Center,
                    VerticalAlignment.Top);

                x += barWidth + gap;
            }
        }

        private static void DrawDonut(
            ICanvas canvas,
            RectF bounds,
            IReadOnlyList<ChartSlice> slices)
        {
            var total = slices.Sum(slice => slice.Value);
            if (total <= 0)
                return;

            var sideBySide = bounds.Width >= 340;
            var diameter = Math.Min(
                sideBySide ? bounds.Height - 12 : bounds.Width * 0.62f,
                168f);
            var originX = sideBySide
                ? 8f
                : (bounds.Width - diameter) / 2f;
            var originY = sideBySide
                ? (bounds.Height - diameter) / 2f
                : 4f;
            var center = new PointF(
                originX + diameter / 2f,
                originY + diameter / 2f);
            var outer = diameter / 2f;
            var inner = Math.Max(8f, outer - 22f);
            var cursor = -90f;
            var assigned = 0m;

            for (var index = 0; index < slices.Count; index++)
            {
                var slice = slices[index];
                var end = index == slices.Count - 1
                    ? 360m
                    : assigned + slice.Value / total * 360m;
                var sweep = (float)(end - assigned);
                assigned = end;

                if (sweep <= 0.05f)
                    continue;

                canvas.FillColor = Color.FromArgb(slice.ColorHex);

                if (sweep >= 359.9f)
                {
                    canvas.FillCircle(center, outer);
                    canvas.FillColor = Colors.White;
                    canvas.FillCircle(center, inner);
                }
                else
                {
                    FillSector(canvas, center, outer, inner, cursor, sweep);
                }

                cursor += sweep;
            }

            var legendX = sideBySide ? originX + diameter + 18 : 8;
            var legendY = sideBySide ? 8f : originY + diameter + 12;
            var legendWidth = bounds.Width - legendX - 8;

            foreach (var slice in slices)
            {
                canvas.FillColor = Color.FromArgb(slice.ColorHex);
                canvas.FillRoundedRectangle(legendX, legendY + 3, 10, 10, 3);
                canvas.FontColor = Color.FromArgb("#10213B");
                canvas.FontSize = 12;
                canvas.DrawString(
                    Fit(slice.Label, 18),
                    legendX + 16,
                    legendY,
                    legendWidth * 0.62f,
                    16,
                    HorizontalAlignment.Left,
                    VerticalAlignment.Center);
                canvas.FontColor = Color.FromArgb("#6B7687");
                canvas.DrawString(
                    slice.AmountText,
                    legendX + legendWidth * 0.62f,
                    legendY,
                    legendWidth * 0.38f,
                    16,
                    HorizontalAlignment.Right,
                    VerticalAlignment.Center);
                legendY += 22;
            }
        }

        private static void FillSector(
            ICanvas canvas,
            PointF center,
            float outerRadius,
            float innerRadius,
            float startDegrees,
            float sweepDegrees)
        {
            var path = new PathF();
            var steps = Math.Clamp(
                (int)Math.Ceiling(sweepDegrees / 6f),
                2,
                90);

            path.MoveTo(RingPoint(center, outerRadius, startDegrees));

            for (var step = 1; step <= steps; step++)
            {
                path.LineTo(RingPoint(
                    center,
                    outerRadius,
                    startDegrees + sweepDegrees * step / steps));
            }

            for (var step = steps; step >= 0; step--)
            {
                path.LineTo(RingPoint(
                    center,
                    innerRadius,
                    startDegrees + sweepDegrees * step / steps));
            }

            path.Close();
            canvas.FillPath(path);
        }

        private static PointF RingPoint(
            PointF center,
            float radius,
            float degrees)
        {
            var radians = degrees * (MathF.PI / 180f);
            return new PointF(
                center.X + radius * MathF.Cos(radians),
                center.Y + radius * MathF.Sin(radians));
        }

        private static void DrawLine(
            ICanvas canvas,
            RectF bounds,
            IReadOnlyList<ChartSlice> slices)
        {
            var max = (float)Math.Max(1m, slices.Max(slice => slice.Value));
            var plot = new RectF(8, 16, bounds.Width - 16, bounds.Height - 48);
            var step = slices.Count == 1
                ? 0
                : plot.Width / (slices.Count - 1);
            var points = new PointF[slices.Count];

            for (var i = 0; i < slices.Count; i++)
            {
                var x = slices.Count == 1
                    ? plot.Center.X
                    : plot.Left + step * i;
                var y = plot.Bottom - plot.Height * (float)(slices[i].Value / (decimal)max);
                points[i] = new PointF(x, y);
            }

            var area = new PathF();
            area.MoveTo(points[0].X, plot.Bottom);
            foreach (var point in points)
                area.LineTo(point);
            area.LineTo(points[^1].X, plot.Bottom);
            area.Close();
            canvas.FillColor = Color.FromArgb("#223157D5");
            canvas.FillPath(area);

            var line = new PathF();
            line.MoveTo(points[0]);
            for (var i = 1; i < points.Length; i++)
                line.LineTo(points[i]);

            canvas.StrokeColor = Color.FromArgb("#3157D5");
            canvas.StrokeSize = 2.5f;
            canvas.StrokeLineCap = LineCap.Round;
            canvas.DrawPath(line);

            canvas.FillColor = Colors.White;
            canvas.StrokeColor = Color.FromArgb("#3157D5");
            canvas.StrokeSize = 2;
            foreach (var point in points)
            {
                canvas.FillCircle(point, 4);
                canvas.DrawCircle(point, 4);
            }

            canvas.StrokeColor = Color.FromArgb("#E5E6E3");
            canvas.StrokeSize = 1;
            canvas.DrawLine(plot.Left, plot.Bottom, plot.Right, plot.Bottom);

            canvas.FontColor = Color.FromArgb("#6B7687");
            canvas.FontSize = 11;
            var labelStep = slices.Count <= 6 ? 1 : 2;
            for (var i = 0; i < slices.Count; i++)
            {
                if (i % labelStep != 0 && i != slices.Count - 1)
                    continue;

                canvas.DrawString(
                    slices[i].Label,
                    points[i].X - 28,
                    plot.Bottom + 6,
                    56,
                    18,
                    HorizontalAlignment.Center,
                    VerticalAlignment.Top);
            }
        }

        private static string Fit(string text, int max)
        {
            if (string.IsNullOrWhiteSpace(text) || text.Length <= max)
                return text;

            return text[..(max - 1)] + "…";
        }
    }
}
