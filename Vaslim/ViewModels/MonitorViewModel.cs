using System.Collections.ObjectModel;
using Vaslim.Helpers;
using Vaslim.Services;

namespace Vaslim.ViewModels;

/// <summary>
/// Live site monitor. One shared instance feeds both the desktop sidebar and the phone "Monitor" tab.
/// </summary>
public sealed class MonitorViewModel : LocalizedViewModel
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(30);

    private readonly ISiteMonitorService _monitorService;
    private CancellationTokenSource? _cts;

    public MonitorViewModel(ISiteMonitorService monitorService, ILocalizationService localization)
        : base(localization)
    {
        _monitorService = monitorService;
        Sites = new ObservableCollection<SiteStatusViewModel>(
            monitorService.Sites.Select(s => new SiteStatusViewModel(s, localization)));
    }

    public ObservableCollection<SiteStatusViewModel> Sites { get; }

    public string SummaryText
    {
        get
        {
            int known = Sites.Count(s => s.State != SiteState.Unknown);
            if (known == 0)
                return L["Monitor_Checking"];

            int online = Sites.Count(s => s.State == SiteState.Online);
            return L.Format("Monitor_Summary", online, Sites.Count);
        }
    }

    public Color SummaryColor
    {
        get
        {
            int known = Sites.Count(s => s.State != SiteState.Unknown);
            if (known == 0)
                return AppColors.Running;

            int online = Sites.Count(s => s.State == SiteState.Online);
            if (online == Sites.Count) return AppColors.Good;
            if (online == 0) return AppColors.Bad;
            return AppColors.Warn;
        }
    }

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

    protected override void OnLanguageChanged()
    {
        foreach (var site in Sites)
            site.Refresh();
        OnPropertyChanged(nameof(SummaryText));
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
            if (ct.IsCancellationRequested)
                return;

            site.SetOnline(alive);
            OnPropertyChanged(nameof(SummaryText));
            OnPropertyChanged(nameof(SummaryColor));
        }));
}
