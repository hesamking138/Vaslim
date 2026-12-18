namespace Vaslim.Services;

public interface IPingService
{
    /// <summary>Round-trip time in ms, or -1 on timeout / failure.</summary>
    Task<long> PingAsync(string host, int timeoutMs = 2000);
}
