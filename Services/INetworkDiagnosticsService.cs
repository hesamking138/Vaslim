using Vaslim.Models;

namespace Vaslim.Services;

/// <summary>The individual probes behind the Diagnostics page. Each one records its own traffic.</summary>
public interface INetworkDiagnosticsService
{
    Task<SpeedTestResult> RunSpeedTestAsync(CancellationToken ct = default);
    Task<long> PingAsync(string host);
    Task<bool> CheckTcpPortAsync(string host, int port);
    Task<bool> CheckUdpAsync(string dnsServer);

    /// <summary>First resolved address, or "Failed" when none came back. Throws on resolver errors.</summary>
    Task<string> ResolveDnsAsync(string host);

    Task<string> GetPublicIpAsync();
    string GetLocalIp();
}
