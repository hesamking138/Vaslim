using Vaslim.Helpers;
using Vaslim.Models;
using Vaslim.Services;

namespace Vaslim.ViewModels;

public sealed class GameServerViewModel : ObservableObject
{
    private readonly ILocalizationService _l;
    private int _pingValue;
    private bool _hasResult;

    public GameServerViewModel(GameServer server, ILocalizationService localization)
    {
        _l = localization;
        Name = server.Name;
        Region = server.Region;
        Address = server.Address;
    }

    public string Name { get; }
    public string Region { get; }
    public string Address { get; }

    public bool HasResult => _hasResult;

    /// <summary>Latest round-trip time in ms; -1 means timeout. Only meaningful when <see cref="HasResult"/>.</summary>
    public int PingValue => _pingValue;

    public string PingText =>
        !_hasResult ? "—"
        : _pingValue < 0 ? _l["Common_Timeout"]
        : $"{_pingValue} ms";

    public Color PingColor =>
        !_hasResult ? AppColors.Idle
        : _pingValue < 0 ? AppColors.Bad
        : _pingValue < 50 ? AppColors.Good
        : _pingValue < 100 ? AppColors.Warn
        : AppColors.Bad;

    public Color StatusColor =>
        !_hasResult ? AppColors.Idle
        : _pingValue >= 0 ? AppColors.Good
        : AppColors.Bad;

    /// <summary>Applies a ping result (-1 means timeout / failure).</summary>
    public void ApplyLatency(int latency)
    {
        _pingValue = latency;
        _hasResult = true;
        OnPropertyChanged(nameof(HasResult));
        OnPropertyChanged(nameof(PingValue));
        OnPropertyChanged(nameof(PingText));
        OnPropertyChanged(nameof(PingColor));
        OnPropertyChanged(nameof(StatusColor));
    }

    public void Refresh() => OnPropertyChanged(nameof(PingText));
}
