using Microsoft.Maui.Controls.Shapes;

namespace TripSplit.Views;

public class ShareMeter : Grid
{
    public static readonly BindableProperty ProgressProperty =
        BindableProperty.Create(
            nameof(Progress),
            typeof(double),
            typeof(ShareMeter),
            0d,
            propertyChanged: (bindable, _, _) => ((ShareMeter)bindable).Apply());

    public static readonly BindableProperty FillColorProperty =
        BindableProperty.Create(
            nameof(FillColor),
            typeof(Color),
            typeof(ShareMeter),
            Color.FromArgb("#4A914D"),
            propertyChanged: (bindable, _, _) => ((ShareMeter)bindable).Apply());

    private readonly Border _fill;

    public ShareMeter()
    {
        HeightRequest = 10;
        MinimumHeightRequest = 10;
        var track = new Border
        {
            HeightRequest = 10,
            BackgroundColor = Color.FromArgb("#EDF4E9"),
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 5 },
            HorizontalOptions = LayoutOptions.Fill
        };
        _fill = new Border
        {
            HeightRequest = 10,
            WidthRequest = 0,
            BackgroundColor = Color.FromArgb("#4A914D"),
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 5 },
            HorizontalOptions = LayoutOptions.Start,
            VerticalOptions = LayoutOptions.Fill
        };
        Children.Add(track);
        Children.Add(_fill);
        SizeChanged += (_, _) => Apply();
    }

    public double Progress
    {
        get => (double)GetValue(ProgressProperty);
        set => SetValue(ProgressProperty, value);
    }

    public Color FillColor
    {
        get => (Color)GetValue(FillColorProperty);
        set => SetValue(FillColorProperty, value);
    }

    private void Apply()
    {
        var progress = double.IsFinite(Progress) ? Math.Clamp(Progress, 0, 1) : 0;
        _fill.BackgroundColor = FillColor;
        _fill.WidthRequest = Width > 0 ? Width * progress : 0;
    }
}
