using TripSplit.ViewModels;

namespace TripSplit.Views;

[QueryProperty(nameof(TripId), "tripId")]
public partial class TripDetailsPage : ContentPage
{
    private readonly TripDetailsViewModel _viewModel;

    public string TripId { get; set; } =
        string.Empty;

    public TripDetailsPage(
        TripDetailsViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;

        BindingContext = _viewModel;
        SizeChanged += (_, _) => UpdateLayout();
    }

    private void UpdateLayout()
    {
        if (Width <= 0)
            return;

        var wide = ResponsiveLayout.IsWide(Width);
        ContentHost.Padding = wide
            ? new Thickness(28, 8, 28, 36)
            : new Thickness(0, 0, 0, 24);
        Hero.HeightRequest = wide ? 340 : 400;
        Hero.Margin = wide ? new Thickness(0) : new Thickness(0);
        HeroTitle.FontSize = wide ? 32 : 26;
        if (EditCaption is Button edit)
            edit.Text = wide ? "Редагувати" : "Змінити";

        SummaryGrid.ColumnDefinitions[0].Width = wide ? new GridLength(1.3, GridUnitType.Star) : new GridLength(1, GridUnitType.Star);
        SummaryGrid.ColumnDefinitions[1].Width = wide ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        SummaryGrid.ColumnDefinitions[2].Width = wide ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        if (!wide)
        {
            SummaryGrid.RowDefinitions.Clear();
            SummaryGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            SummaryGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            SummaryGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            SetCell(SummaryGrid.Children[0], 0, 0);
            SetCell(SummaryGrid.Children[1], 0, 1);
            SetCell(SummaryGrid.Children[2], 0, 2);
        }
        else
        {
            SummaryGrid.RowDefinitions.Clear();
            SummaryGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            SetCell(SummaryGrid.Children[0], 0, 0);
            SetCell(SummaryGrid.Children[1], 1, 0);
            SetCell(SummaryGrid.Children[2], 2, 0);
        }

        DetailsGrid.ColumnDefinitions[1].Width = wide
            ? new GridLength(0.9, GridUnitType.Star)
            : new GridLength(0);
        if (!wide)
        {
            if (DetailsGrid.RowDefinitions.Count < 2)
            {
                DetailsGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                DetailsGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            }
            SetCell(DetailsGrid.Children[1], 0, 1);
        }
        else
        {
            SetCell(DetailsGrid.Children[1], 1, 0);
        }
        if (CoverCaption is Button cover)
            cover.Text = wide ? "Змінити фото" : "Фото";
        if (ResetCaption is Button reset)
            reset.Text = wide ? "Скинути" : "↺";
    }

    private static void SetCell(IView view, int column, int row)
    {
        if (view is not BindableObject bindable)
            return;

        bindable.SetValue(Microsoft.Maui.Controls.Grid.ColumnProperty, column);
        bindable.SetValue(Microsoft.Maui.Controls.Grid.RowProperty, row);
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }

    private async void OnEditClicked(object? sender, EventArgs e)
    {
        if (_viewModel.TripId <= 0)
            return;

        await Shell.Current.GoToAsync(
            $"{nameof(AddTripPage)}?tripId={_viewModel.TripId}");
    }

    private async void OnCoverMenuClicked(object? sender, EventArgs e)
    {
        var action = await DisplayActionSheetAsync(
            "Обкладинка",
            "Скасувати",
            null,
            "Повернути стандартну");

        if (action == "Повернути стандартну")
            await _viewModel.ResetCoverAsync();
    }

    private async void OnChangeCoverClicked(object? sender, EventArgs e)
    {
        FileResult? photo;

        try
        {
            photo = await MediaPicker.Default.PickPhotoAsync(
                new MediaPickerOptions
                {
                    Title = "Обкладинка подорожі"
                });
        }
        catch (Exception)
        {
            try
            {
                photo = await FilePicker.Default.PickAsync(
                    new PickOptions
                    {
                        PickerTitle = "Обкладинка подорожі",
                        FileTypes = FilePickerFileType.Images
                    });
            }
            catch (Exception)
            {
                return;
            }
        }

        if (photo is null)
            return;

        await using var stream = await photo.OpenReadAsync();

        await _viewModel.UploadCoverAsync(
            stream,
            photo.FileName,
            photo.ContentType);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (!int.TryParse(
                TripId,
                out var tripId))
        {
            return;
        }

        _viewModel.TripId =
            tripId;

        await _viewModel.LoadAsync();
    }
}