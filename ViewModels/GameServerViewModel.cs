using Vaslim.Helpers;
using Vaslim.Models;

namespace Vaslim.ViewModels;

public sealed class GameServerViewModel : ObservableObject
{
    private int _pingValue;
    private Color _statusColor = AppColors.Idle;

    public GameServerViewModel(GameServer server)
    {
        Name = server.Name;
        Region = server.Region;
        Address = server.Address;
    }

    public string Name { get; }
    public string Region { get; }
    public string Address { get; }

    public int PingValue
    {
        get => _pingValue;
        private set
        {
            if (SetProperty(ref _pingValue, value))
                OnPropertyChanged(nameof(PingColor));
        }
    }

    public Color PingColor => PingValue switch
    {
        -1 => AppColors.Bad,
        < 50 => AppColors.Good,
        < 100 => AppColors.Warn,
        _ => AppColors.Bad
    };

    public Color StatusColor
    {
        get => _statusColor;
        private set => SetProperty(ref _statusColor, value);
    }

    /// <summary>Applies a ping result (-1 means timeout / failure).</summary>
    public void ApplyLatency(int latency)
    {
        PingValue = latency;
        StatusColor = latency >= 0 ? AppColors.Good : AppColors.Bad;
    }
}
