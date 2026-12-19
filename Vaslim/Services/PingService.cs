using System.Net.NetworkInformation;

namespace Vaslim.Services;

public sealed class PingService : IPingService
{
    public async Task<long> PingAsync(string host, int timeoutMs = 2000)
    {
        try
        {
            using var ping = new Ping();
            var reply = await ping.SendPingAsync(host, timeoutMs);
            return reply.Status == IPStatus.Success ? reply.RoundtripTime : -1;
        }
        catch
        {
            return -1;
        }
    }
}
