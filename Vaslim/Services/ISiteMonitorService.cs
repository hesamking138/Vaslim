using Vaslim.Models;

namespace Vaslim.Services;

public interface ISiteMonitorService
{
    IReadOnlyList<MonitoredSite> Sites { get; }
    Task<bool> IsAliveAsync(string url, CancellationToken ct = default);
}
