using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Vaslim.Models;

namespace Vaslim.Services;

public sealed class NetworkDiagnosticsService : INetworkDiagnosticsService
{
    private const string DownloadUrl = "https://speed.cloudflare.com/__down?bytes=2000000";
    private const string UploadUrl = "https://speed.cloudflare.com/__up";
    private const int UploadBurstBytes = 1_000_000;

    private readonly HttpClient _http;
    private readonly IPingService _ping;
    private readonly ITrafficCounter _traffic;

    public NetworkDiagnosticsService(HttpClient http, IPingService ping, ITrafficCounter traffic)
    {
        _http = http;
        _traffic = traffic;
        _ping = ping;
    }

    public async Task<SpeedTestResult> RunSpeedTestAsync(CancellationToken ct = default)
    {
        double peakDownloadMbps;
        try
        {
            peakDownloadMbps = await MeasureDownloadAsync(ct);
        }
        catch
        {
            return new SpeedTestResult(false, 0, 0);
        }

        double peakUploadMbps = 0;
        try
        {
            peakUploadMbps = await MeasureUploadAsync(ct);
        }
        catch
        {
            // Upload endpoint unreachable: still online, just no upload figure.
        }

        return new SpeedTestResult(true, peakDownloadMbps, peakUploadMbps);
    }

    private async Task<double> MeasureDownloadAsync(CancellationToken ct)
    {
        double peak = 0;
        var total = Stopwatch.StartNew();

        while (total.Elapsed.TotalSeconds < 4.5)
        {
            var burst = Stopwatch.StartNew();
            using var response = await _http.GetAsync(DownloadUrl, ct);
            response.EnsureSuccessStatusCode();
            var data = await response.Content.ReadAsByteArrayAsync(ct);
            burst.Stop();

            _traffic.Record(data.Length);
            peak = Math.Max(peak, ToMbps(data.Length, burst.Elapsed));
        }

        return peak;
    }

    /// <summary>Uploads real payloads for ~3 s and keeps the best burst.</summary>
    private async Task<double> MeasureUploadAsync(CancellationToken ct)
    {
        var payload = new byte[UploadBurstBytes];
        double peak = 0;
        var total = Stopwatch.StartNew();

        while (total.Elapsed.TotalSeconds < 3)
        {
            using var content = new ByteArrayContent(payload);
            content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/octet-stream");

            var burst = Stopwatch.StartNew();
            using var response = await _http.PostAsync(UploadUrl, content, ct);
            response.EnsureSuccessStatusCode();
            burst.Stop();

            _traffic.Record(payload.Length);
            peak = Math.Max(peak, ToMbps(payload.Length, burst.Elapsed));
        }

        return peak;
    }

    private static double ToMbps(long bytes, TimeSpan elapsed) =>
        elapsed.TotalSeconds <= 0 ? 0 : (bytes * 8 / elapsed.TotalSeconds) / 1_000_000.0;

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

    public Task<DnsQueryResult> QueryDnsAsync(string dnsServer, string host) =>
        QueryDnsAsync(dnsServer, host, 53, TimeSpan.FromSeconds(3));

    public async Task<DnsQueryResult> QueryDnsAsync(string dnsServer, string host, int port, TimeSpan timeout)
    {
        try
        {
            ushort id = (ushort)Random.Shared.Next(ushort.MaxValue + 1);
            byte[] query = DnsPacket.BuildQuery(host, id);
            var serverAddress = IPAddress.Parse(dnsServer);

            using var udp = new UdpClient(AddressFamily.InterNetwork);
            using var cts = new CancellationTokenSource(timeout);

            var sw = Stopwatch.StartNew();
            await udp.SendAsync(query, query.Length, new IPEndPoint(serverAddress, port));
            var reply = await udp.ReceiveAsync(cts.Token);
            sw.Stop();

            _traffic.Record(query.Length + reply.Buffer.Length);

            if (!reply.RemoteEndPoint.Address.Equals(serverAddress) ||
                !DnsPacket.TryParseReply(reply.Buffer, id, out var address))
            {
                return new DnsQueryResult(false, null, sw.ElapsedMilliseconds);
            }

            return new DnsQueryResult(true, address, sw.ElapsedMilliseconds);
        }
        catch
        {
            return new DnsQueryResult(false, null, -1);
        }
    }

    public async Task<string?> GetPublicIpAsync()
    {
        try
        {
            string ip = (await _http.GetStringAsync("https://api.ipify.org")).Trim();
            return ip.Length > 0 ? ip : null;
        }
        catch
        {
            return null;
        }
        finally
        {
            _traffic.Record(512);
        }
    }

    public string? GetLocalIp()
    {
        try
        {
            return NetworkInterface.GetAllNetworkInterfaces()
                .Where(i => i.OperationalStatus == OperationalStatus.Up)
                .SelectMany(i => i.GetIPProperties().UnicastAddresses)
                .FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetwork
                                     && !a.Address.ToString().StartsWith("127."))?.Address.ToString();
        }
        catch
        {
            return null;
        }
    }
}
