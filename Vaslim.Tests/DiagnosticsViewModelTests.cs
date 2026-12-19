using Vaslim.Helpers;
using Vaslim.Localization;
using Vaslim.Models;
using Vaslim.Services;
using Vaslim.ViewModels;

namespace Vaslim.Tests;

public class DiagnosticsViewModelTests
{
    private sealed class Fixture
    {
        public FakeDiagnostics Net { get; } = new();
        public TrafficCounter Traffic { get; } = new();
        public FakeDialogService Dialogs { get; } = new();
        public FakeClipboard Clipboard { get; } = new();
        public LocalizationService L { get; }
        public DiagnosticsViewModel Vm { get; }

        public Fixture(string language = "en")
        {
            L = TestUtil.Localization(language);
            var monitor = new MonitorViewModel(new FakeSiteMonitorService(), L);
            Vm = new DiagnosticsViewModel(
                Net, Traffic, Dialogs, Clipboard, new ImmediateDispatcher(), new FakeAppInfo(), monitor, L,
                new FixedTimeProvider(new DateTimeOffset(2026, 12, 19, 10, 30, 0, TimeSpan.Zero)))
            {
                CopiedFeedbackDuration = TimeSpan.FromSeconds(30)
            };
        }

        public Task Run() => Vm.RunTestCommand.ExecuteAsync();
    }

    [Fact]
    public void Starts_idle_with_copy_disabled()
    {
        var f = new Fixture();

        Assert.Equal("Idle", f.Vm.InternetStatusText);
        Assert.Equal("Run diagnostics", f.Vm.RunButtonText);
        Assert.Equal("— ms", f.Vm.PingCard.Value);
        Assert.Equal("0", f.Vm.DataValue);
        Assert.Equal("B", f.Vm.DataUnit);
        Assert.Equal("Google", f.Vm.SelectedDns.Name);
        Assert.False(f.Vm.CopyResultsCommand.CanExecute(null));
        Assert.False(f.Vm.CanCopyResults);                         // button is greyed out
        Assert.True(f.Vm.ShowCopyIcon);
        Assert.True(f.Vm.RunTestCommand.CanExecute(null));
    }

    [Fact]
    public async Task A_successful_run_fills_every_tile()
    {
        var f = new Fixture();

        await f.Run();

        Assert.Equal("Online", f.Vm.InternetStatusText);
        Assert.Equal(AppColors.Good, f.Vm.InternetStatusColor);
        Assert.Equal("93.5", f.Vm.DownloadText);
        Assert.Equal("41.0", f.Vm.UploadText);

        Assert.Equal("24 ms", f.Vm.PingCard.Value);
        Assert.Equal("Reply from 8.8.8.8", f.Vm.PingCard.Subtitle);
        Assert.Equal(AppColors.Good, f.Vm.PingCard.StateColor);

        Assert.Equal("Open", f.Vm.TcpCard.Value);
        Assert.Equal("Port 80 reachable", f.Vm.TcpCard.Subtitle);

        Assert.Equal("Success", f.Vm.UdpCard.Value);
        Assert.Equal("Port 53 answered", f.Vm.UdpCard.Subtitle);

        Assert.Equal("142.250.1.1", f.Vm.DnsCard.Value);
        Assert.Equal("Resolved by Google in 31 ms", f.Vm.DnsCard.Subtitle);

        Assert.Equal("203.0.113.7", f.Vm.PublicIpCard.Value);
        Assert.Equal("192.168.1.20", f.Vm.LocalIpCard.Value);

        Assert.Equal("Run diagnostics", f.Vm.RunButtonText);
        Assert.True(f.Vm.CopyResultsCommand.CanExecute(null));
        Assert.True(f.Vm.CanCopyResults);
    }

    [Fact]
    public async Task Every_probe_goes_to_the_selected_dns_server()
    {
        var f = new Fixture();
        f.Vm.SelectedDns = f.Vm.DnsServers.Single(d => d.Name == "Cloudflare");

        await f.Run();

        Assert.Equal(new[] { "1.1.1.1" }, f.Net.PingHosts);
        Assert.Equal(new[] { ("1.1.1.1", "google.com") }, f.Net.DnsQueries);
        Assert.Equal("Reply from 1.1.1.1", f.Vm.PingCard.Subtitle);
        Assert.Contains("Cloudflare", f.Vm.DnsCard.Subtitle);
    }

    [Fact]
    public async Task A_ping_timeout_marks_the_tile_as_failed()
    {
        var f = new Fixture();
        f.Net.PingResult = -1;

        await f.Run();

        Assert.Equal("Timed out", f.Vm.PingCard.Value);
        Assert.Equal("No reply from 8.8.8.8", f.Vm.PingCard.Subtitle);
        Assert.Equal(AppColors.Bad, f.Vm.PingCard.StateColor);
    }

    [Fact]
    public async Task A_closed_tcp_port_is_reported()
    {
        var f = new Fixture();
        f.Net.TcpOpen = false;

        await f.Run();

        Assert.Equal("Closed", f.Vm.TcpCard.Value);
        Assert.Equal("Connection refused", f.Vm.TcpCard.Subtitle);
    }

    [Fact]
    public async Task Silence_from_the_resolver_fails_both_the_udp_and_dns_tiles()
    {
        var f = new Fixture();
        f.Net.Dns = new DnsQueryResult(false, null, -1);

        await f.Run();

        Assert.Equal("Failed", f.Vm.UdpCard.Value);
        Assert.Equal("UDP/DNS blocked", f.Vm.UdpCard.Subtitle);
        Assert.Equal("Failed", f.Vm.DnsCard.Value);
        Assert.Equal("No answer from Google", f.Vm.DnsCard.Subtitle);
    }

    [Fact]
    public async Task A_reply_without_an_address_still_proves_udp_works()
    {
        var f = new Fixture();
        f.Net.Dns = new DnsQueryResult(true, null, 12);

        await f.Run();

        Assert.Equal("Success", f.Vm.UdpCard.Value);
        Assert.Equal("Failed", f.Vm.DnsCard.Value);
        Assert.Equal("Google returned no address", f.Vm.DnsCard.Subtitle);
    }

    [Fact]
    public async Task Missing_ip_information_is_shown_as_unknown_or_not_found()
    {
        var f = new Fixture();
        f.Net.PublicIp = null;
        f.Net.LocalIp = null;

        await f.Run();

        Assert.Equal("Unknown", f.Vm.PublicIpCard.Value);
        Assert.Equal("Not found", f.Vm.LocalIpCard.Value);
    }

    [Fact]
    public async Task An_offline_speed_test_shows_zero_speeds()
    {
        var f = new Fixture();
        f.Net.Speed = new SpeedTestResult(false, 0, 0);

        await f.Run();

        Assert.Equal("Offline", f.Vm.InternetStatusText);
        Assert.Equal(AppColors.Bad, f.Vm.InternetStatusColor);
        Assert.Equal("0", f.Vm.DownloadText);
        Assert.Equal("0", f.Vm.UploadText);
    }

    [Fact]
    public async Task An_unexpected_error_is_shown_and_the_app_stays_usable()
    {
        var f = new Fixture();
        f.Net.ThrowOnPing = new InvalidOperationException("boom");

        await f.Run();

        Assert.Equal(new[] { ("Error", "boom") }, f.Dialogs.Errors);
        Assert.Equal("Run diagnostics", f.Vm.RunButtonText);
        Assert.True(f.Vm.RunTestCommand.CanExecute(null));
        Assert.False(f.Vm.CopyResultsCommand.CanExecute(null));   // nothing complete to copy
        Assert.False(f.Vm.CanCopyResults);
    }

    [Fact]
    public async Task While_running_the_button_says_so_and_both_buttons_are_disabled()
    {
        var f = new Fixture();
        f.Net.SpeedGate = new TaskCompletionSource();

        Task running = f.Run();

        Assert.Equal("Running…", f.Vm.RunButtonText);
        Assert.Equal("Testing", f.Vm.InternetStatusText);
        Assert.False(f.Vm.RunTestCommand.CanExecute(null));
        Assert.False(f.Vm.CopyResultsCommand.CanExecute(null));

        f.Net.SpeedGate.SetResult();
        await running;

        Assert.Equal("Run diagnostics", f.Vm.RunButtonText);
        Assert.True(f.Vm.RunTestCommand.CanExecute(null));
        Assert.True(f.Vm.CopyResultsCommand.CanExecute(null));
    }

    [Fact]
    public async Task Starting_another_run_disables_copy_until_it_finishes()
    {
        var f = new Fixture();
        await f.Run();
        Assert.True(f.Vm.CopyResultsCommand.CanExecute(null));

        f.Net.SpeedGate = new TaskCompletionSource();
        Task second = f.Run();
        Assert.False(f.Vm.CopyResultsCommand.CanExecute(null));

        f.Net.SpeedGate.SetResult();
        await second;
        Assert.True(f.Vm.CopyResultsCommand.CanExecute(null));
    }

    [Fact]
    public async Task Copy_puts_a_readable_report_on_the_clipboard()
    {
        var f = new Fixture();
        await f.Run();

        await f.Vm.CopyResultsCommand.ExecuteAsync();

        string text = f.Clipboard.Text!;
        Assert.Equal(1, f.Clipboard.Calls);
        Assert.Contains("Vaslim? – Network diagnostics", text);
        Assert.Contains("2026-12-19 10:30", text);
        Assert.Contains("DNS server: Google (8.8.8.8)", text);
        Assert.Contains("Internet connectivity: Online", text);
        Assert.Contains("Download: 93.5 Mbps", text);
        Assert.Contains("Upload: 41.0 Mbps", text);
        Assert.Contains("ICMP ping: 24 ms (Reply from 8.8.8.8)", text);
        Assert.Contains("DNS resolution: 142.250.1.1 (Resolved by Google in 31 ms)", text);
        Assert.Contains("Public IP: 203.0.113.7 (External)", text);
        Assert.Contains("Local IP: 192.168.1.20 (Internal)", text);
    }

    [Fact]
    public async Task The_report_names_the_server_that_was_actually_tested()
    {
        var f = new Fixture();
        await f.Run();

        f.Vm.SelectedDns = f.Vm.DnsServers.Single(d => d.Name == "Quad9");   // changed after the run

        Assert.Contains("DNS server: Google (8.8.8.8)", f.Vm.BuildReport());
    }

    [Fact]
    public async Task The_report_is_written_in_the_current_language()
    {
        var f = new Fixture("fa");
        await f.Run();

        string report = f.Vm.BuildReport();

        Assert.Contains(Strings.Get("fa", "Diag_Download") + ": 93.5 Mbps", report);
        Assert.Contains(Strings.Get("fa", "Card_Ping_Title") + ": 24 ms", report);
    }

    [Fact]
    public async Task Copying_briefly_swaps_the_clipboard_icon_for_a_check_mark()
    {
        var f = new Fixture();
        await f.Run();
        Assert.True(f.Vm.ShowCopyIcon);
        Assert.False(f.Vm.IsCopied);

        f.Vm.CopiedFeedbackDuration = TimeSpan.FromMilliseconds(250);
        await f.Vm.CopyResultsCommand.ExecuteAsync();

        Assert.True(f.Vm.IsCopied);
        Assert.False(f.Vm.ShowCopyIcon);                           // check mark instead of the clipboard

        await TestUtil.WaitUntil(() => !f.Vm.IsCopied);
        Assert.True(f.Vm.ShowCopyIcon);
    }

    [Fact]
    public async Task Data_used_follows_the_traffic_counter()
    {
        var f = new Fixture();

        f.Traffic.Record(2048);

        Assert.Equal("2.0", f.Vm.DataValue);
        Assert.Equal("KB", f.Vm.DataUnit);
        await Task.CompletedTask;
    }

    [Fact]
    public async Task Switching_language_retranslates_tiles_status_and_button()
    {
        var f = new Fixture("en");
        await f.Run();

        f.L.SetLanguage("fa");

        Assert.Equal(Strings.Get("fa", "Card_Ping_Title"), f.Vm.PingCard.Title);
        Assert.Equal(string.Format(Strings.Get("fa", "Card_Ping_Reply"), "8.8.8.8"), f.Vm.PingCard.Subtitle);
        Assert.Equal("24 ms", f.Vm.PingCard.Value);                       // raw values stay as they are
        Assert.Equal(Strings.Get("fa", "Diag_Status_Online"), f.Vm.InternetStatusText);
        Assert.Equal(Strings.Get("fa", "Diag_Run"), f.Vm.RunButtonText);
    }

    [Fact]
    public async Task Choosing_a_dns_server_from_the_list_applies_it()
    {
        var f = new Fixture();
        f.Dialogs.ChooseResult = "Quad9 · 9.9.9.9";

        await f.Vm.ChooseDnsCommand.ExecuteAsync();

        Assert.Equal("Quad9", f.Vm.SelectedDns.Name);
        Assert.Equal(new[] { "Google · 8.8.8.8", "Cloudflare · 1.1.1.1", "Quad9 · 9.9.9.9" }, f.Dialogs.LastOptions);
    }

    [Fact]
    public async Task Cancelling_the_dns_list_keeps_the_current_server()
    {
        var f = new Fixture();
        f.Dialogs.ChooseResult = null;

        await f.Vm.ChooseDnsCommand.ExecuteAsync();

        Assert.Equal("Google", f.Vm.SelectedDns.Name);
    }

    [Fact]
    public void Clearing_the_selection_is_ignored()
    {
        var f = new Fixture();

        f.Vm.SelectedDns = null!;

        Assert.Equal("Google", f.Vm.SelectedDns.Name);
    }
}
