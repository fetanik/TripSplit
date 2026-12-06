using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using TripSplit.Models;
using TripSplit.Services;

namespace TripSplit.ViewModels;

public class BalancesViewModel : BaseViewModel
{
    private readonly TripApiService _tripApiService;

    private string _totalExpensesText =
        "0,00 грн";

    private string _toReceiveText =
        "0,00 грн";

    private string _toPayText =
        "0,00 грн";

    private bool _hasSettlements;
    private bool _hasPayments;
    private bool _loaded;
    private bool _isRecordingPayment;
    private bool _isPayMenuOpen;
    private string _payMenuTransfer = string.Empty;
    private string _payMenuAmount = string.Empty;
    private Settlement? _paySettlement;
    private string _draftAmount = string.Empty;
    private string _draftNote = string.Empty;
    private DateTime _draftPaidAt = DateTime.Today;
    private Settlement? _draftSettlement;

    public int TripId { get; set; }

    public string ToReceiveText
    {
        get => _toReceiveText;
        set => SetProperty(ref _toReceiveText, value);
    }

    public string ToPayText
    {
        get => _toPayText;
        set => SetProperty(ref _toPayText, value);
    }

    public string TotalExpensesText
    {
        get => _totalExpensesText;

        set => SetProperty(
            ref _totalExpensesText,
            value);
    }

    public bool HasSettlements
    {
        get => _hasSettlements;

        set
        {
            if (SetProperty(
                    ref _hasSettlements,
                    value))
            {
                OnPropertyChanged(
                    nameof(HasNoSettlements));
            }
        }
    }

    public bool HasNoSettlements =>
        _loaded && !HasSettlements;

    public bool HasPayments
    {
        get => _hasPayments;
        set => SetProperty(ref _hasPayments, value);
    }

    public bool IsPayMenuOpen
    {
        get => _isPayMenuOpen;
        set => SetProperty(ref _isPayMenuOpen, value);
    }

    public string PayMenuTransfer
    {
        get => _payMenuTransfer;
        set => SetProperty(ref _payMenuTransfer, value);
    }

    public string PayMenuAmount
    {
        get => _payMenuAmount;
        set => SetProperty(ref _payMenuAmount, value);
    }

    public bool IsRecordingPayment
    {
        get => _isRecordingPayment;
        set => SetProperty(ref _isRecordingPayment, value);
    }

    public string DraftAmount
    {
        get => _draftAmount;
        set => SetProperty(ref _draftAmount, value);
    }

    public string DraftNote
    {
        get => _draftNote;
        set => SetProperty(ref _draftNote, value);
    }

    public DateTime DraftPaidAt
    {
        get => _draftPaidAt;
        set => SetProperty(ref _draftPaidAt, value);
    }

    public string DraftTransferText =>
        _draftSettlement is null
            ? string.Empty
            : _draftSettlement.TransferText;

    public ObservableCollection<ParticipantBalance> Balances { get; }
        = new();

    public ObservableCollection<Settlement> Settlements { get; }
        = new();

    public ObservableCollection<SettlementPaymentRecord> Payments { get; }
        = new();

    public ICommand OpenPayMenuCommand { get; }

    public ICommand ClosePayMenuCommand { get; }

    public ICommand OpenPrivat24Command { get; }

    public ICommand CopyAmountCommand { get; }

    public ICommand BeginPaymentCommand { get; }

    public ICommand CancelPaymentCommand { get; }

    public ICommand SavePaymentCommand { get; }

    public ICommand UndoPaymentCommand { get; }

    public BalancesViewModel(
        TripApiService tripApiService)
    {
        _tripApiService = tripApiService;

        OpenPayMenuCommand = new Command<Settlement>(OpenPayMenu);
        ClosePayMenuCommand = new Command(() => IsPayMenuOpen = false);
        OpenPrivat24Command = new Command(async () => await OpenPrivat24Async());
        CopyAmountCommand = new Command(async () => await CopyAmountAsync());
        BeginPaymentCommand = new Command<Settlement>(BeginPayment);
        CancelPaymentCommand = new Command(CancelPayment);
        SavePaymentCommand = new Command(async () => await SavePaymentAsync());
        UndoPaymentCommand = new Command<SettlementPaymentRecord>(
            async payment => await UndoPaymentAsync(payment));
    }

    public async Task LoadAsync()
    {
        if (TripId <= 0 || IsBusy)
            return;

        try
        {
            IsBusy = true;

            var result =
                await _tripApiService
                    .GetBalancesAsync(TripId);

            if (result is null)
            {
                await Shell.Current.DisplayAlertAsync(
                    "Помилка",
                    "Не вдалося отримати баланси.",
                    "OK");

                return;
            }

            TotalExpensesText =
                result.TotalExpensesText;

            ToReceiveText = UiFormat.Money(
                result.Balances
                    .Where(item => item.Balance > 0)
                    .Sum(item => item.Balance));

            ToPayText = UiFormat.Money(
                result.Balances
                    .Where(item => item.Balance < 0)
                    .Sum(item => -item.Balance));

            var peak = result.Balances
                .Select(item => Math.Abs(item.Balance))
                .DefaultIfEmpty(1)
                .Max();

            if (peak <= 0)
                peak = 1;

            Balances.Clear();

            foreach (var balance in result.Balances)
            {
                balance.BarWidth =
                    16 + (double)(Math.Abs(balance.Balance) / peak) * 110;

                Balances.Add(balance);
            }

            Settlements.Clear();

            foreach (var settlement in result.Settlements)
            {
                Settlements.Add(settlement);
            }

            HasSettlements =
                Settlements.Count > 0;

            Payments.Clear();

            foreach (var payment in result.Payments ?? [])
                Payments.Add(payment);

            HasPayments = Payments.Count > 0;

            _loaded = true;
            OnPropertyChanged(nameof(HasNoSettlements));
            await LoadComparisonAsync();
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync(
                "Помилка",
                UiErrors.ForUser(ex, "Не вдалося завантажити баланси."),
                "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void BeginPayment(Settlement? settlement)
    {
        if (settlement is null)
            return;

        _draftSettlement = settlement;
        DraftAmount = settlement.Amount.ToString(
            "0.00",
            CultureInfo.GetCultureInfo("uk-UA"));
        DraftNote = string.Empty;
        DraftPaidAt = DateTime.Today;
        IsRecordingPayment = true;
        OnPropertyChanged(nameof(DraftTransferText));
    }

    private void CancelPayment()
    {
        IsRecordingPayment = false;
        _draftSettlement = null;
    }

    private async Task SavePaymentAsync()
    {
        if (_draftSettlement is null || TripId <= 0 || IsBusy)
            return;

        if (!TryParseAmount(DraftAmount, out var amount) || amount <= 0)
        {
            await Shell.Current.DisplayAlertAsync(
                "Переказ",
                "Введіть суму, більшу за нуль.",
                "OK");
            return;
        }

        if (amount > _draftSettlement.Amount)
        {
            await Shell.Current.DisplayAlertAsync(
                "Переказ",
                "Сума не може перевищувати рекомендований залишок. Можна вказати меншу суму.",
                "OK");
            return;
        }

        try
        {
            IsBusy = true;

            var paidAt = new DateTimeOffset(
                DraftPaidAt.Year,
                DraftPaidAt.Month,
                DraftPaidAt.Day,
                12,
                0,
                0,
                TimeSpan.Zero);

            await _tripApiService.CreatePaymentAsync(
                TripId,
                _draftSettlement.FromParticipantId,
                _draftSettlement.ToParticipantId,
                amount,
                paidAt,
                DraftNote);

            IsRecordingPayment = false;
            _draftSettlement = null;
            IsBusy = false;
            await LoadAsync();
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync(
                "Переказ",
                UiErrors.ForUser(ex, "Не вдалося зберегти переказ."),
                "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void OpenPayMenu(Settlement? settlement)
    {
        if (settlement is null)
            return;

        _paySettlement = settlement;
        PayMenuTransfer = settlement.TransferText;
        PayMenuAmount = settlement.AmountText;
        IsPayMenuOpen = true;
    }

    public string ComparisonText { get; private set; } = string.Empty;

    public string GreedyCountText { get; private set; } = "—";

    public string ExactCountText { get; private set; } = "—";

    public string GreedyTimeText { get; private set; } = "—";

    public string ExactTimeText { get; private set; } = "—";

    public string SavedTransfersText { get; private set; } = "—";

    public string ReductionText { get; private set; } = "—";

    public string ComparisonNote { get; private set; } = string.Empty;

    public bool HasComparisonNote { get; private set; }

    public double GreedyBarWidth { get; private set; }

    public double ExactBarWidth { get; private set; }

    private async Task LoadComparisonAsync()
    {
        var comparison = await _tripApiService.GetSettlementComparisonAsync(TripId);
        if (comparison is null)
            return;

        var completed = comparison.ExactSearchCompleted &&
                        comparison.ExactTransactionCount is not null;
        GreedyCountText = $"{comparison.GreedyTransactionCount} переказів";
        ExactCountText = completed
            ? $"{comparison.ExactTransactionCount!.Value} переказів"
            : "не завершено";
        GreedyTimeText = FormatDuration(comparison.GreedyElapsedMilliseconds);
        ExactTimeText = FormatDuration(comparison.ExactElapsedMilliseconds);
        SavedTransfersText = completed
            ? comparison.SavedTransactions.ToString()
            : "—";
        ReductionText = completed && comparison.GreedyTransactionCount > 0
            ? $"{comparison.SavedTransactions * 100 / comparison.GreedyTransactionCount}%"
            : "—";
        ComparisonNote = completed ? string.Empty : comparison.Note;
        HasComparisonNote = !string.IsNullOrWhiteSpace(ComparisonNote);
        var exactCount = completed ? comparison.ExactTransactionCount!.Value : 0;
        var scale = Math.Max(comparison.GreedyTransactionCount, exactCount);
        GreedyBarWidth = scale == 0 ? 0 : 160d * comparison.GreedyTransactionCount / scale;
        ExactBarWidth = completed && scale > 0 ? 160d * exactCount / scale : 0;
        ComparisonText = completed
            ? $"Жадібний {GreedyCountText}, точний {ExactCountText}."
            : ComparisonNote;

        OnPropertyChanged(nameof(ComparisonText));
        OnPropertyChanged(nameof(GreedyCountText));
        OnPropertyChanged(nameof(ExactCountText));
        OnPropertyChanged(nameof(GreedyTimeText));
        OnPropertyChanged(nameof(ExactTimeText));
        OnPropertyChanged(nameof(SavedTransfersText));
        OnPropertyChanged(nameof(ReductionText));
        OnPropertyChanged(nameof(ComparisonNote));
        OnPropertyChanged(nameof(HasComparisonNote));
        OnPropertyChanged(nameof(GreedyBarWidth));
        OnPropertyChanged(nameof(ExactBarWidth));
    }

    private static string FormatDuration(long milliseconds) =>
        milliseconds <= 0 ? "менше 1 мс" : $"{milliseconds} мс";

    private async Task OpenPrivat24Async()
    {
        var link = _paySettlement?.ToPaymentLink?.Trim();
        if (!string.IsNullOrWhiteSpace(link) &&
            Uri.TryCreate(link, UriKind.Absolute, out var uri) &&
            uri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase))
        {
            await Launcher.Default.OpenAsync(uri);
            return;
        }

        var openGeneral = await Shell.Current.DisplayAlertAsync(
            "Немає особистого посилання",
            "У отримувача немає коректного https-посилання. Можна скопіювати суму або відкрити загальну сторінку Приват24. Борг не буде позначено сплаченим.",
            "Відкрити Приват24",
            "Залишитися");

        if (openGeneral)
            await Launcher.Default.OpenAsync("https://next.privat24.ua/");
    }

    private async Task CopyAmountAsync()
    {
        if (_paySettlement is null)
            return;

        await Clipboard.Default.SetTextAsync(
            _paySettlement.Amount.ToString(
                "0.00",
                CultureInfo.GetCultureInfo("uk-UA")));
    }

    private async Task UndoPaymentAsync(SettlementPaymentRecord? payment)
    {
        if (payment is null || TripId <= 0)
            return;

        var confirmed = await Shell.Current.DisplayAlertAsync(
            "Скасувати цей виконаний переказ?",
            $"{payment.TransferText} на {payment.AmountText} буде прибрано з історії, а баланси перерахуються.",
            "Скасувати",
            "Залишити");

        if (!confirmed)
            return;

        try
        {
            await _tripApiService.DeletePaymentAsync(TripId, payment.Id);
            await LoadAsync();
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync(
                "Переказ",
                UiErrors.ForUser(ex, "Не вдалося скасувати переказ."),
                "OK");
        }
    }

    private static bool TryParseAmount(string? text, out decimal amount)
    {
        var culture = CultureInfo.GetCultureInfo("uk-UA");
        var value = text?.Trim().Replace(" ", string.Empty) ?? string.Empty;

        if (decimal.TryParse(
                value,
                NumberStyles.Number,
                culture,
                out amount))
        {
            return true;
        }

        return decimal.TryParse(
            value.Replace(',', '.'),
            NumberStyles.Number,
            CultureInfo.InvariantCulture,
            out amount);
    }
}