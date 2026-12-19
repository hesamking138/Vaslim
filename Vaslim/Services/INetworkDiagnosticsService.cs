using Vaslim.Models;

namespace Vaslim.Services;

/// <summary>The individual probes behind the Diagnostics page. Each one records its own traffic.</summary>
public interface INetworkDiagnosticsService
{
    Task<SpeedTestResult> RunSpeedTestAsync(CancellationToken ct = default);
    Task<long> PingAsync(string host);
    Task<bool> CheckTcpPortAsync(string host, int port);

    /// <summary>Sends a real DNS "A" query to <paramref name="dnsServer"/> on UDP port 53.</summary>
    Task<DnsQueryResult> QueryDnsAsync(string dnsServer, string host);

    /// <summary>Null when the lookup failed.</summary>
    Task<string?> GetPublicIpAsync();

    /// <summary>Null when no active IPv4 interface was found.</summary>
    string? GetLocalIp();
}
