using Vaslim.Helpers;
using Vaslim.Services;

namespace Vaslim.ViewModels;

public sealed class DiagnosticsViewModel : ObservableObject
{
    private const string IdleButtonText = "RUN_TEST_SEQUENCE";

    private readonly INetworkDiagnosticsService _network;
    private readonly ITrafficCounter _traffic;
    private readonly IDialogService _dialogs;

    private string _internetStatus = "--";
    private string _speed = "0 / 0 Mbps";
    private string _dataExchanged;
    private string _runButtonText = IdleButtonText;
    private string _selectedDns = "Google";

    public DiagnosticsViewModel(
        INetworkDiagnosticsService network,
        ITrafficCounter traffic,
        IDialogService dialogs,
        MonitorViewModel monitor)
    {
        _network = network;
        _traffic = traffic;
        _dialogs = dialogs;
        Monitor = monitor;

        PingCard = new DiagnosticCardViewModel("ICMP (PING)", "-- ms", "Ready");
        TcpCard = new DiagnosticCardViewModel("TCP HANDSHAKE", "--", "Port 80 status");
        UdpCard = new DiagnosticCardViewModel("UDP", "--", "Port");
        DnsCard = new DiagnosticCardViewModel("DNS RESOLUTION", "--", "Latency/IP", isCompact: true);
        PublicIpCard = new DiagnosticCardViewModel("PUBLIC IP", "0.0.0.0", "External", isCompact: true);
        LocalIpCard = new DiagnosticCardViewModel("LOCAL IP", "0.0.0.0", "Internal", isCompact: true);
        Cards = new List<DiagnosticCardViewModel> { PingCard, TcpCard, UdpCard, DnsCard, PublicIpCard, LocalIpCard };

        _dataExchanged = ByteFormatter.Format(_traffic.TotalBytes);
        _traffic.Changed += OnTrafficChanged;

        RunTestCommand = new AsyncRelayCommand(RunTestAsync);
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

    public IList<string> DnsOptions { get; } = new List<string> { "Google", "Cloudflare", "Quad9" };

    public string SelectedDns
    {
        get => _selectedDns;
        set => SetProperty(ref _selectedDns, value);
    }

    public string InternetStatus
    {
        get => _internetStatus;
        private set => SetProperty(ref _internetStatus, value);
    }

    public string Speed
    {
        get => _speed;
        private set => SetProperty(ref _speed, value);
    }

    public string DataExchanged
    {
        get => _dataExchanged;
        private set => SetProperty(ref _dataExchanged, value);
    }

    public string RunButtonText
    {
        get => _runButtonText;
        private set => SetProperty(ref _runButtonText, value);
    }

    public AsyncRelayCommand RunTestCommand { get; }

    private void OnTrafficChanged(object? sender, EventArgs e) =>
        MainThread.BeginInvokeOnMainThread(() =>
            DataExchanged = ByteFormatter.Format(_traffic.TotalBytes));

    private async Task RunTestAsync()
    {
        RunButtonText = "PROBING...";

        try
        {
            // 1. Speed test
            InternetStatus = "TESTING";
            Speed = "0 / 0 Mbps";
            var speed = await _network.RunSpeedTestAsync();
            InternetStatus = speed.IsOnline ? "ONLINE" : "OFFLINE";
            Speed = speed.IsOnline
                ? $"{speed.DownloadMbps:F2} / {speed.UploadMbps:F2} Mbps"
                : "0 / 0 Mbps";

            // 2. ICMP ping
            PingCard.Value = "...";
            long pingTime = await _network.PingAsync("8.8.8.8");
            PingCard.Value = pingTime >= 0 ? $"{pingTime} ms" : "TIMEOUT";
            PingCard.Subtitle = pingTime >= 0 ? "Connection Stable" : "High Latency";

            // 3. TCP handshake
            TcpCard.Value = "...";
            bool tcpOpen = await _network.CheckTcpPortAsync("google.com", 80);
            TcpCard.Value = tcpOpen ? "OPEN" : "CLOSED";
            TcpCard.Subtitle = tcpOpen ? "Port 80 reachable" : "Connection Refused";

            // 4. UDP probe
            UdpCard.Value = "...";
            bool udpOk = await _network.CheckUdpAsync("8.8.8.8");
            UdpCard.Value = udpOk ? "SUCCESS" : "FAILED";
            UdpCard.Subtitle = udpOk ? "UDP Port 53 Active" : "UDP/DNS Blocked";

            // 5. DNS resolution
            DnsCard.Value = "...";
            DnsCard.Value = await _network.ResolveDnsAsync("google.com");
            DnsCard.Subtitle = "Resolved successfully";

            // 6. IP info
            PublicIpCard.Value = "Fetching...";
            PublicIpCard.Value = await _network.GetPublicIpAsync();

            LocalIpCard.Value = "Fetching...";
            LocalIpCard.Value = _network.GetLocalIp();
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync(ex.Message);
        }
        finally
        {
            RunButtonText = IdleButtonText;
        }
    }
}
