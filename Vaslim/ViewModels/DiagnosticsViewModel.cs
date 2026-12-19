using System.Globalization;
using System.Text;
using Vaslim.Helpers;
using Vaslim.Models;
using Vaslim.Services;

namespace Vaslim.ViewModels;

public sealed class DiagnosticsViewModel : LocalizedViewModel
{
    private enum InternetState { Idle, Testing, Online, Offline }

    private readonly INetworkDiagnosticsService _network;
    private readonly ITrafficCounter _traffic;
    private readonly IDialogService _dialogs;
    private readonly IClipboardService _clipboard;
    private readonly IUiDispatcher _dispatcher;
    private readonly IAppInfoService _appInfo;
    private readonly TimeProvider _time;

    private InternetState _internetState = InternetState.Idle;
    private string _downloadText = "—";
    private string _uploadText = "—";
    private string _dataValue = "0";
    private string _dataUnit = "B";
    private bool _isRunning;
    private bool _hasResults;
    private bool _isCopied;
    private DnsServer _selectedDns;
    private DnsServer? _reportDns;

    public DiagnosticsViewModel(
        INetworkDiagnosticsService network,
        ITrafficCounter traffic,
        IDialogService dialogs,
        IClipboardService clipboard,
        IUiDispatcher dispatcher,
        IAppInfoService appInfo,
        MonitorViewModel monitor,
        ILocalizationService localization,
        TimeProvider time)
        : base(localization)
    {
        _network = network;
        _traffic = traffic;
        _dialogs = dialogs;
        _clipboard = clipboard;
        _dispatcher = dispatcher;
        _appInfo = appInfo;
        _time = time;
        Monitor = monitor;

        DnsServers = new List<DnsServer>
        {
            new("Google", "8.8.8.8"),
            new("Cloudflare", "1.1.1.1"),
            new("Quad9", "9.9.9.9"),
        };
        _selectedDns = DnsServers[0];

        PingCard = new DiagnosticCardViewModel(L, "Card_Ping_Title", LocText.Text("— ms"), LocText.Of("Card_Ping_Idle"));
        TcpCard = new DiagnosticCardViewModel(L, "Card_Tcp_Title", LocText.Text("—"), LocText.Of("Card_Tcp_Idle"));
        UdpCard = new DiagnosticCardViewModel(L, "Card_Udp_Title", LocText.Text("—"), LocText.Of("Card_Udp_Idle"));
        DnsCard = new DiagnosticCardViewModel(L, "Card_Dns_Title", LocText.Text("—"), LocText.Of("Card_Dns_Idle"), isCompact: true);
        PublicIpCard = new DiagnosticCardViewModel(L, "Card_PublicIp_Title", LocText.Text("0.0.0.0"), LocText.Of("Card_PublicIp_Idle"), isCompact: true);
        LocalIpCard = new DiagnosticCardViewModel(L, "Card_LocalIp_Title", LocText.Text("0.0.0.0"), LocText.Of("Card_LocalIp_Idle"), isCompact: true);
        Cards = new List<DiagnosticCardViewModel> { PingCard, TcpCard, UdpCard, DnsCard, PublicIpCard, LocalIpCard };

        UpdateDataUsed();
        _traffic.Changed += (_, _) => _dispatcher.Post(UpdateDataUsed);

        RunTestCommand = new AsyncRelayCommand(RunTestAsync);
        ChooseDnsCommand = new AsyncRelayCommand(ChooseDnsAsync);
        CopyResultsCommand = new AsyncRelayCommand(CopyResultsAsync, () => _hasResults);
    }

    /// <summary>The live monitor, shown as a sidebar on desktop.</summary>
    public MonitorViewModel Monitor { get; }

    public DiagnosticCardViewModel PingCard { get; }
    public DiagnosticCardViewModel TcpCard { get; }
    public DiagnosticCardViewModel UdpCard { get; }
    public DiagnosticCardViewModel DnsCard { get; }
    public DiagnosticCardViewModel PublicIpCard { get; }
    public DiagnosticCardViewModel LocalIpCard { get; }

    public IList<DiagnosticCardViewModel> Cards { get; }

    /// <summary>Resolvers the probes are sent to. Ping, UDP and DNS all use the selected one.</summary>
    public IList<DnsServer> DnsServers { get; }

    public DnsServer SelectedDns
    {
        get => _selectedDns;
        set
        {
            if (value is not null)
                SetProperty(ref _selectedDns, value);
        }
    }

    public string InternetStatusText => _internetState switch
    {
        InternetState.Testing => L["Diag_Status_Testing"],
        InternetState.Online => L["Diag_Status_Online"],
        InternetState.Offline => L["Diag_Status_Offline"],
        _ => L["Diag_Status_Idle"]
    };

    public Color InternetStatusColor => _internetState switch
    {
        InternetState.Testing => AppColors.Running,
        InternetState.Online => AppColors.Good,
        InternetState.Offline => AppColors.Bad,
        _ => AppColors.Idle
    };

    public string DownloadText
    {
        get => _downloadText;
        private set => SetProperty(ref _downloadText, value);
    }

    public string UploadText
    {
        get => _uploadText;
        private set => SetProperty(ref _uploadText, value);
    }

    public string DataValue
    {
        get => _dataValue;
        private set => SetProperty(ref _dataValue, value);
    }

    public string DataUnit
    {
        get => _dataUnit;
        private set => SetProperty(ref _dataUnit, value);
    }

    public string RunButtonText => _isRunning ? L["Diag_Running"] : L["Diag_Run"];

    /// <summary>True for a moment after the report was copied; swaps the clipboard icon for a check mark.</summary>
    public bool IsCopied
    {
        get => _isCopied;
        private set
        {
            if (SetProperty(ref _isCopied, value))
                OnPropertyChanged(nameof(ShowCopyIcon));
        }
    }

    /// <summary>Clipboard icon is shown while this is true, the check mark while <see cref="IsCopied"/> is.</summary>
    public bool ShowCopyIcon => !IsCopied;

    /// <summary>False (button greyed out) until a run has finished.</summary>
    public bool CanCopyResults => _hasResults;

    /// <summary>How long the check mark stays visible after copying.</summary>
    public TimeSpan CopiedFeedbackDuration { get; set; } = TimeSpan.FromSeconds(1.5);

    public AsyncRelayCommand RunTestCommand { get; }

    /// <summary>Phone: opens a pick list for the DNS server.</summary>
    public AsyncRelayCommand ChooseDnsCommand { get; }

    /// <summary>Copies the last finished run to the clipboard. Disabled until a run has finished.</summary>
    public AsyncRelayCommand CopyResultsCommand { get; }

    protected override void OnLanguageChanged()
    {
        foreach (var card in Cards)
            card.Refresh();
        OnPropertyChanged(nameof(InternetStatusText));
        OnPropertyChanged(nameof(RunButtonText));
    }

    /// <summary>Plain-text summary of the current results, in the current language.</summary>
    public string BuildReport()
    {
        var dns = _reportDns ?? SelectedDns;
        var sb = new StringBuilder();

        sb.AppendLine($"{_appInfo.Name} – {L["Diag_Title"]}");
        sb.AppendLine(_time.GetLocalNow().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
        sb.AppendLine();
        sb.AppendLine($"{L["Diag_DnsServer"]}: {dns.Name} ({dns.Address})");
        sb.AppendLine($"{L["Diag_Connectivity"]}: {InternetStatusText}");
        sb.AppendLine($"{L["Diag_Download"]}: {DownloadText} Mbps");
        sb.AppendLine($"{L["Diag_Upload"]}: {UploadText} Mbps");
        sb.AppendLine($"{L["Diag_DataUsed"]}: {DataValue} {DataUnit}");
        sb.AppendLine();

        foreach (var card in Cards)
            sb.AppendLine($"{card.Title}: {card.Value} ({card.Subtitle})");

        return sb.ToString().TrimEnd();
    }

    private async Task CopyResultsAsync()
    {
        try
        {
            await _clipboard.SetTextAsync(BuildReport());
        }
        catch
        {
            return; // clipboard unavailable: nothing to confirm
        }

        IsCopied = true;
        _ = ClearCopiedAsync();
    }

    private async Task ClearCopiedAsync()
    {
        await Task.Delay(CopiedFeedbackDuration);
        IsCopied = false;
    }

    private async Task ChooseDnsAsync()
    {
        var options = DnsServers.Select(d => $"{d.Name} · {d.Address}").ToList();
        string? choice = await _dialogs.ChooseAsync(L["Diag_DnsServer"], L["Common_Cancel"], options);
        int index = choice is null ? -1 : options.IndexOf(choice);
        if (index >= 0)
            SelectedDns = DnsServers[index];
    }

    private void UpdateDataUsed()
    {
        var (value, unit) = ByteFormatter.Split(_traffic.TotalBytes);
        DataValue = value;
        DataUnit = unit;
    }

    private void SetInternetState(InternetState state)
    {
        _internetState = state;
        OnPropertyChanged(nameof(InternetStatusText));
        OnPropertyChanged(nameof(InternetStatusColor));
    }

    private void SetHasResults(bool value)
    {
        _hasResults = value;
        OnPropertyChanged(nameof(CanCopyResults));
        CopyResultsCommand.NotifyCanExecuteChanged();
    }

    private void SetRunning(bool running)
    {
        _isRunning = running;
        OnPropertyChanged(nameof(RunButtonText));
    }

    private static string Mbps(double value) => value.ToString("F1", CultureInfo.InvariantCulture);

    private async Task RunTestAsync()
    {
        SetRunning(true);
        SetHasResults(false);
        var dns = SelectedDns;

        try
        {
            // 1. Speed test
            SetInternetState(InternetState.Testing);
            DownloadText = "—";
            UploadText = "—";
            var speed = await _network.RunSpeedTestAsync();
            SetInternetState(speed.IsOnline ? InternetState.Online : InternetState.Offline);
            DownloadText = speed.IsOnline ? Mbps(speed.DownloadMbps) : "0";
            UploadText = speed.IsOnline ? Mbps(speed.UploadMbps) : "0";

            // 2. ICMP ping to the selected resolver
            PingCard.SetRunning();
            long ping = await _network.PingAsync(dns.Address);
            if (ping >= 0)
                PingCard.Set(CardState.Ok, LocText.Text($"{ping} ms"), LocText.Of("Card_Ping_Reply", dns.Address));
            else
                PingCard.Set(CardState.Fail, LocText.Of("Common_Timeout"), LocText.Of("Card_Ping_NoReply", dns.Address));

            // 3. TCP handshake
            TcpCard.SetRunning();
            bool tcpOpen = await _network.CheckTcpPortAsync("google.com", 80);
            TcpCard.Set(
                tcpOpen ? CardState.Ok : CardState.Fail,
                LocText.Of(tcpOpen ? "Common_Open" : "Common_Closed"),
                LocText.Of(tcpOpen ? "Card_Tcp_Reachable" : "Card_Tcp_Refused"));

            // 4 + 5. One real DNS query answers both the UDP probe and the DNS resolution tile
            UdpCard.SetRunning();
            DnsCard.SetRunning();
            var query = await _network.QueryDnsAsync(dns.Address, "google.com");

            UdpCard.Set(
                query.Responded ? CardState.Ok : CardState.Fail,
                LocText.Of(query.Responded ? "Common_Success" : "Common_Failed"),
                LocText.Of(query.Responded ? "Card_Udp_Active" : "Card_Udp_Blocked"));

            if (query.Address is not null)
                DnsCard.Set(CardState.Ok, LocText.Text(query.Address),
                    LocText.Of("Card_Dns_Resolved", dns.Name, query.LatencyMs));
            else if (query.Responded)
                DnsCard.Set(CardState.Fail, LocText.Of("Common_Failed"), LocText.Of("Card_Dns_NoRecord", dns.Name));
            else
                DnsCard.Set(CardState.Fail, LocText.Of("Common_Failed"), LocText.Of("Card_Dns_NoAnswer", dns.Name));

            // 6. IP info
            PublicIpCard.Set(CardState.Running, LocText.Of("Common_Fetching"), LocText.Of("Card_PublicIp_Idle"));
            string? publicIp = await _network.GetPublicIpAsync();
            PublicIpCard.Set(
                publicIp is null ? CardState.Fail : CardState.Ok,
                publicIp is null ? LocText.Of("Common_Unknown") : LocText.Text(publicIp),
                LocText.Of("Card_PublicIp_Idle"));

            string? localIp = _network.GetLocalIp();
            LocalIpCard.Set(
                localIp is null ? CardState.Fail : CardState.Ok,
                localIp is null ? LocText.Of("Common_NotFound") : LocText.Text(localIp),
                LocText.Of("Card_LocalIp_Idle"));

            _reportDns = dns;
            SetHasResults(true);
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync(L["Common_Error"], ex.Message);
        }
        finally
        {
            SetRunning(false);
            CopyResultsCommand.NotifyCanExecuteChanged();
        }
    }
}
