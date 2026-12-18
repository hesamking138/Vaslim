using System.Collections.ObjectModel;
using Vaslim.Models;
using Vaslim.Services;

namespace Vaslim.ViewModels;

public sealed class GamePingViewModel : ObservableObject
{
    private static readonly TimeSpan PingInterval = TimeSpan.FromSeconds(3);

    private readonly IPingService _pingService;
    private readonly Dictionary<string, List<GameServerViewModel>> _serversByGame;

    private GameCategory? _selectedCategory;
    private bool _isMenuOpen;
    private CancellationTokenSource? _cts;

    public GamePingViewModel(IGameCatalog catalog, IPingService pingService)
    {
        _pingService = pingService;

        Categories = new ObservableCollection<GameCategory>(catalog.GetCategories());

        // Built once so a game keeps its last ping values when you switch away and back.
        _serversByGame = Categories.ToDictionary(
            c => c.GameTitle,
            c => c.Servers.Select(s => new GameServerViewModel(s)).ToList());

        ToggleMenuCommand = new RelayCommand(() => IsMenuOpen = !IsMenuOpen);
        CloseMenuCommand = new RelayCommand(() => IsMenuOpen = false);
    }

    public ObservableCollection<GameCategory> Categories { get; }

    /// <summary>Servers of the selected game.</summary>
    public ObservableCollection<GameServerViewModel> Servers { get; } = new();

    public GameCategory? SelectedCategory
    {
        get => _selectedCategory;
        set
        {
            if (!SetProperty(ref _selectedCategory, value) || value is null)
                return;

            IsMenuOpen = false;

            Servers.Clear();
            foreach (var server in _serversByGame[value.GameTitle])
                Servers.Add(server);

            OnPropertyChanged(nameof(IsGameSelected));
            OnPropertyChanged(nameof(ShowEmptyState));
            OnPropertyChanged(nameof(HeaderText));
        }
    }

    public bool IsGameSelected => SelectedCategory is not null;
    public bool ShowEmptyState => SelectedCategory is null;

    public string HeaderText => SelectedCategory is null
        ? "// SELECT_A_GAME"
        : $"// {SelectedCategory.GameTitle}_SERVERS";

    /// <summary>Phone only: the "island" game picker overlay.</summary>
    public bool IsMenuOpen
    {
        get => _isMenuOpen;
        private set => SetProperty(ref _isMenuOpen, value);
    }

    public RelayCommand ToggleMenuCommand { get; }
    public RelayCommand CloseMenuCommand { get; }

    /// <summary>Called by the page when it appears. Safe to call repeatedly.</summary>
    public void StartPinging()
    {
        if (_cts is not null)
            return;

        _cts = new CancellationTokenSource();
        _ = PingLoopAsync(_cts.Token);
    }

    /// <summary>Called by the page when it disappears.</summary>
    public void StopPinging()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
    }

    private async Task PingLoopAsync(CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                if (SelectedCategory is not null && Servers.Count > 0)
                {
                    var snapshot = Servers.ToList();
                    await Task.WhenAll(snapshot.Select(async server =>
                    {
                        long latency = await _pingService.PingAsync(server.Address);
                        if (!ct.IsCancellationRequested)
                            server.ApplyLatency((int)latency);
                    }));
                }

                await Task.Delay(PingInterval, ct);
            }
        }
        catch (OperationCanceledException)
        {
            // StopPinging() was called.
        }
    }
}
