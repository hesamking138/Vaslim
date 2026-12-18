using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Vaslim.Models;

namespace Vaslim.Services;

public sealed class NetworkDiagnosticsService : INetworkDiagnosticsService
{
    private const string SpeedTestUrl = "https://speed.cloudflare.com/__down?bytes=2000000";

    private readonly HttpClient _http;
    private readonly IPingService _ping;
    private readonly ITrafficCounter _traffic;

    public NetworkDiagnosticsService(HttpClient http, IPingService ping, ITrafficCounter traffic)
    {
        _http = http;
        _ping = ping;
        _traffic = traffic;
    }

    public async Task<SpeedTestResult> RunSpeedTestAsync(CancellationToken ct = default)
    {
        try
        {
            double peakDownloadMbps = 0;
            var sw = Stopwatch.StartNew();

            while (sw.Elapsed.TotalSeconds < 5)
            {
                var burstSw = Stopwatch.StartNew();
                using var response = await _http.GetAsync(SpeedTestUrl, ct);
                var data = await response.Content.ReadAsByteArrayAsync(ct);
                burstSw.Stop();

                long bytesReceived = data.Length;
                _traffic.Record(bytesReceived);

                double burstMbps = ((bytesReceived * 8) / burstSw.Elapsed.TotalSeconds) / 1_000_000.0;
                if (burstMbps > peakDownloadMbps) peakDownloadMbps = burstMbps;

                if (sw.Elapsed.TotalSeconds >= 4.5) break;
            }

            // Upload "simulation" (same as before): time a 10 KB POST.
            using var uploadContent = new StringContent(new string('a', 10000));
            var upSw = Stopwatch.StartNew();
            using var upResponse = await _http.PostAsync(SpeedTestUrl, uploadContent, ct);
            upSw.Stop();
            _traffic.Record(10000);
            double peakUploadMbps = (80000 / upSw.Elapsed.TotalSeconds) / 1_000_000.0;

            return new SpeedTestResult(true, peakDownloadMbps, peakUploadMbps);
        }
        catch
        {
            return new SpeedTestResult(false, 0, 0);
        }
    }

    public async Task<long> PingAsync(string host)
    {
        long rtt = await _ping.PingAsync(host);
        _traffic.Record(128);
        return rtt;
    }

    public async Task<bool> CheckTcpPortAsync(string host, int port)
    {
        bool open = false;
        try
        {
            using var client = new TcpClient();
            var connect = client.ConnectAsync(host, port);
            if (await Task.WhenAny(connect, Task.Delay(3000)) == connect)
                open = client.Connected;
        }
        catch
        {
            open = false;
        }
        _traffic.Record(512);
        return open;
    }

    public async Task<bool> CheckUdpAsync(string dnsServer)
    {
        bool ok;
        try
        {
            using var udpClient = new UdpClient();
            udpClient.Client.ReceiveTimeout = 3000;
            udpClient.Client.SendTimeout = 3000;
            var endpoint = new IPEndPoint(IPAddress.Parse(dnsServer), 53);
            await udpClient.Client.ConnectAsync(endpoint);
            ok = true;
        }
        catch
        {
            ok = false;
        }
        _traffic.Record(256);
        return ok;
    }

    public async Task<string> ResolveDnsAsync(string host)
    {
        var ips = await Dns.GetHostAddressesAsync(host);
        _traffic.Record(128);
        return ips.Length > 0 ? ips[0].ToString() : "Failed";
    }

    public async Task<string> GetPublicIpAsync()
    {
        string result;
        try { result = await _http.GetStringAsync("https://api.ipify.org"); }
        catch { result = "Unknown"; }
        _traffic.Record(512);
        return result;
    }

    public string GetLocalIp()
    {
        try
        {
            return NetworkInterface.GetAllNetworkInterfaces()
                .Where(i => i.OperationalStatus == OperationalStatus.Up)
                .SelectMany(i => i.GetIPProperties().UnicastAddresses)
                .FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetwork
                                     && !a.Address.ToString().StartsWith("127."))?.Address.ToString()
                   ?? "Not Found";
        }
        catch
        {
            return "Error";
        }
    }
}
