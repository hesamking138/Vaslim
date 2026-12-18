using System.Collections.ObjectModel;
using Vaslim.Services;

namespace Vaslim.ViewModels;

/// <summary>
/// Live site monitor. One shared instance feeds both the Windows sidebar and the Android "Live Monitor" tab.
/// </summary>
public sealed class MonitorViewModel : ObservableObject
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(30);

    private readonly ISiteMonitorService _monitorService;
    private CancellationTokenSource? _cts;

    public MonitorViewModel(ISiteMonitorService monitorService)
    {
        _monitorService = monitorService;
        Sites = new ObservableCollection<SiteStatusViewModel>(
            monitorService.Sites.Select(s => new SiteStatusViewModel(s)));
    }

    public ObservableCollection<SiteStatusViewModel> Sites { get; }

    /// <summary>Starts polling. Safe to call repeatedly.</summary>
    public void Start()
    {
        if (_cts is not null)
            return;

        _cts = new CancellationTokenSource();
        _ = PollLoopAsync(_cts.Token);
    }

    public void Stop()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
    }

    private async Task PollLoopAsync(CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                await CheckAllAsync(ct);
                await Task.Delay(PollInterval, ct);
            }
        }
        catch (OperationCanceledException)
        {
            // Stop() was called.
        }
    }

    private Task CheckAllAsync(CancellationToken ct) =>
        Task.WhenAll(Sites.ToList().Select(async site =>
        {
            bool alive = await _monitorService.IsAliveAsync(site.Url, ct);
            if (!ct.IsCancellationRequested)
                site.SetOnline(alive);
        }));
}
