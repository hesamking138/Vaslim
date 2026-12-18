using Vaslim.Helpers;
using Vaslim.Models;
using Vaslim.Services;

namespace Vaslim.ViewModels;

public enum SiteState { Unknown, Online, Offline }

public sealed class SiteStatusViewModel : ObservableObject
{
    private readonly ILocalizationService _l;
    private SiteState _state = SiteState.Unknown;

    public SiteStatusViewModel(MonitoredSite site, ILocalizationService localization)
    {
        _l = localization;
        Name = site.Name;
        Url = site.Url;
        Host = Uri.TryCreate(site.Url, UriKind.Absolute, out var uri) ? uri.Host : site.Url;
    }

    public string Name { get; }
    public string Url { get; }
    public string Host { get; }

    public SiteState State => _state;

    public Color StatusColor => _state switch
    {
        SiteState.Online => AppColors.Good,
        SiteState.Offline => AppColors.Bad,
        _ => AppColors.Unknown
    };

    public string StatusText => _state switch
    {
        SiteState.Online => _l["Monitor_Online"],
        SiteState.Offline => _l["Monitor_Offline"],
        _ => _l["Monitor_Checking"]
    };

    public void SetOnline(bool isOnline)
    {
        _state = isOnline ? SiteState.Online : SiteState.Offline;
        OnPropertyChanged(nameof(State));
        OnPropertyChanged(nameof(StatusColor));
        OnPropertyChanged(nameof(StatusText));
    }

    public void Refresh() => OnPropertyChanged(nameof(StatusText));
}
