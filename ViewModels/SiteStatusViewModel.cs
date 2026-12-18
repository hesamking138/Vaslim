using Vaslim.Helpers;
using Vaslim.Models;

namespace Vaslim.ViewModels;

public sealed class SiteStatusViewModel : ObservableObject
{
    private Color _statusColor = AppColors.Unknown;

    public SiteStatusViewModel(MonitoredSite site)
    {
        Name = site.Name;
        Url = site.Url;
    }

    public string Name { get; }
    public string Url { get; }

    public Color StatusColor
    {
        get => _statusColor;
        private set => SetProperty(ref _statusColor, value);
    }

    public void SetOnline(bool isOnline) =>
        StatusColor = isOnline ? AppColors.Good : AppColors.Bad;
}
