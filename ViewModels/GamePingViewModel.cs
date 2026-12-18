using System.Collections.ObjectModel;
using Vaslim.Models;
using Vaslim.Services;

namespace Vaslim.ViewModels;

public sealed class GamePingViewModel : LocalizedViewModel
{
    private static readonly TimeSpan PingInterval = TimeSpan.FromSeconds(3);

    private readonly IPingService _pingService;
    private readonly Dictionary<string, List<GameServerViewModel>> _serversByGame;

    private GameCategory? _selectedCategory;
    private bool _isMenuOpen;
    private CancellationTokenSource? _cts;

    public GamePingViewModel(IGameCatalog catalog, IPingService pingService, ILocalizationService localization)
        : base(localization)
    {
        _pingService = pingService;

        Categories = new ObservableCollection<GameCategory>(catalog.GetCategories());

        // Built once so a service keeps its last ping values when you switch away and back.
        _serversByGame = Categories.ToDictionary(
            c => c.GameTitle,
            c => c.Servers.Select(s => new GameServerViewModel(s, localization)).ToList());

        ToggleMenuCommand = new RelayCommand(() => IsMenuOpen = !IsMenuOpen);
        CloseMenuCommand = new RelayCommand(() => IsMenuOpen = false);
    }

    public ObservableCollection<GameCategory> Categories { get; }

    /// <summary>Endpoints of the selected service.</summary>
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
            OnPropertyChanged(nameof(EndpointsText));
            RefreshSummary();
        }
    }

    public bool IsGameSelected => SelectedCategory is not null;
    public bool ShowEmptyState => SelectedCategory is null;

    public string HeaderText => SelectedCategory?.GameTitle ?? L["Servers_Select"];

    public string EndpointsText => SelectedCategory is null
        ? string.Empty
        : L.Format("Servers_Endpoints", Servers.Count);

    public string SummaryText
    {
        get
        {
            if (SelectedCategory is null || Servers.Count == 0)
                return string.Empty;

            var measured = Servers.Where(s => s.HasResult).ToList();
            if (measured.Count == 0)
                return L["Servers_Measuring"];

            var reachable = measured.Where(s => s.PingValue >= 0).ToList();
            if (reachable.Count == 0)
                return L["Servers_AllDown"];

            int best = reachable.Min(s => s.PingValue);
            int average = (int)Math.Round(reachable.Average(s => s.PingValue));
            return L.Format("Servers_Summary", best, average);
        }
    }

    /// <summary>Phone only: the bottom-sheet service picker.</summary>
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

    protected override void OnLanguageChanged()
    {
        foreach (var servers in _serversByGame.Values)
            foreach (var server in servers)
                server.Refresh();

        OnPropertyChanged(nameof(HeaderText));
        OnPropertyChanged(nameof(EndpointsText));
        RefreshSummary();
    }

    private void RefreshSummary() => OnPropertyChanged(nameof(SummaryText));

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
                    RefreshSummary();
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
