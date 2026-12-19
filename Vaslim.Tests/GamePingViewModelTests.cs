using Vaslim.Helpers;
using Vaslim.Models;
using Vaslim.ViewModels;

namespace Vaslim.Tests;

public class GameServerViewModelTests
{
    private static GameServerViewModel Create() =>
        new(new GameServer("Name", "EU", "host.test"), TestUtil.Localization());

    [Fact]
    public void Starts_unmeasured()
    {
        var server = Create();

        Assert.False(server.HasResult);
        Assert.Equal("—", server.PingText);
        Assert.Equal(AppColors.Idle, server.PingColor);
        Assert.Equal(AppColors.Idle, server.StatusColor);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(49, true)]
    [InlineData(50, false)]
    [InlineData(99, false)]
    public void Fast_pings_are_green_and_medium_pings_amber(int latency, bool green)
    {
        var server = Create();

        server.ApplyLatency(latency);

        Assert.Equal(green ? AppColors.Good : AppColors.Warn, server.PingColor);
        Assert.Equal(AppColors.Good, server.StatusColor);
        Assert.Equal($"{latency} ms", server.PingText);
    }

    [Theory]
    [InlineData(100)]
    [InlineData(450)]
    public void Slow_pings_are_red_but_still_reachable(int latency)
    {
        var server = Create();

        server.ApplyLatency(latency);

        Assert.Equal(AppColors.Bad, server.PingColor);
        Assert.Equal(AppColors.Good, server.StatusColor);
    }

    [Fact]
    public void A_timeout_is_red_and_says_so()
    {
        var server = Create();

        server.ApplyLatency(-1);

        Assert.True(server.HasResult);
        Assert.Equal("Timed out", server.PingText);
        Assert.Equal(AppColors.Bad, server.PingColor);
        Assert.Equal(AppColors.Bad, server.StatusColor);
    }
}

public class GamePingViewModelTests
{
    private static (GamePingViewModel Vm, FakePingService Ping, Vaslim.Services.LocalizationService L) Create()
    {
        var l = TestUtil.Localization("en");
        var ping = new FakePingService();
        return (new GamePingViewModel(new FakeGameCatalog(), ping, l), ping, l);
    }

    private static GameCategory Category(GamePingViewModel vm, string title) =>
        vm.Categories.Single(c => c.GameTitle == title);

    [Fact]
    public void Starts_with_nothing_selected()
    {
        var (vm, _, _) = Create();

        Assert.False(vm.IsGameSelected);
        Assert.True(vm.ShowEmptyState);
        Assert.Equal("Select a service", vm.HeaderText);
        Assert.Equal(string.Empty, vm.SummaryText);
        Assert.Equal(string.Empty, vm.EndpointsText);
        Assert.Empty(vm.Servers);
    }

    [Fact]
    public void Selecting_a_service_lists_its_endpoints()
    {
        var (vm, _, _) = Create();

        vm.SelectedCategory = Category(vm, "Alpha");

        Assert.True(vm.IsGameSelected);
        Assert.False(vm.ShowEmptyState);
        Assert.Equal("Alpha", vm.HeaderText);
        Assert.Equal("2 endpoints", vm.EndpointsText);
        Assert.Equal(new[] { "a1.test", "a2.test" }, vm.Servers.Select(s => s.Address));
        Assert.Equal("Measuring…", vm.SummaryText);
    }

    [Fact]
    public void The_menu_toggles_and_closes_when_a_service_is_picked()
    {
        var (vm, _, _) = Create();

        vm.ToggleMenuCommand.Execute(null);
        Assert.True(vm.IsMenuOpen);

        vm.SelectedCategory = Category(vm, "Beta");
        Assert.False(vm.IsMenuOpen);

        vm.ToggleMenuCommand.Execute(null);
        vm.CloseMenuCommand.Execute(null);
        Assert.False(vm.IsMenuOpen);
    }

    [Fact]
    public async Task Pinging_fills_in_best_and_average_latency()
    {
        var (vm, ping, _) = Create();
        ping.Handler = host => host == "a1.test" ? 10 : 30;
        vm.SelectedCategory = Category(vm, "Alpha");

        vm.StartPinging();
        try
        {
            await TestUtil.WaitUntil(() => vm.SummaryText == "Best 10 ms · Average 20 ms");

            Assert.All(vm.Servers, s => Assert.True(s.HasResult));
        }
        finally
        {
            vm.StopPinging();
        }
    }

    [Fact]
    public async Task Unreachable_endpoints_are_left_out_of_the_average()
    {
        var (vm, ping, _) = Create();
        ping.Handler = host => host == "a1.test" ? -1 : 40;
        vm.SelectedCategory = Category(vm, "Alpha");

        vm.StartPinging();
        try
        {
            await TestUtil.WaitUntil(() => vm.SummaryText == "Best 40 ms · Average 40 ms");
        }
        finally
        {
            vm.StopPinging();
        }
    }

    [Fact]
    public async Task Reports_when_nothing_answers()
    {
        var (vm, ping, _) = Create();
        ping.Handler = _ => -1;
        vm.SelectedCategory = Category(vm, "Alpha");

        vm.StartPinging();
        try
        {
            await TestUtil.WaitUntil(() => vm.SummaryText == "No endpoint reachable");
        }
        finally
        {
            vm.StopPinging();
        }
    }

    [Fact]
    public async Task Does_not_ping_until_a_service_is_selected()
    {
        var (vm, ping, _) = Create();

        vm.StartPinging();
        await Task.Delay(150);
        vm.StopPinging();

        Assert.Equal(0, ping.Calls);
    }

    [Fact]
    public async Task Stops_pinging_when_asked()
    {
        var (vm, ping, _) = Create();
        vm.SelectedCategory = Category(vm, "Beta");

        vm.StartPinging();
        await TestUtil.WaitUntil(() => ping.Calls >= 1);
        vm.StopPinging();
        int callsAtStop = ping.Calls;
        await Task.Delay(150);

        Assert.Equal(callsAtStop, ping.Calls);
    }

    [Fact]
    public async Task A_service_keeps_its_results_when_you_switch_away_and_back()
    {
        var (vm, ping, _) = Create();
        ping.Handler = _ => 25;
        vm.SelectedCategory = Category(vm, "Alpha");

        vm.StartPinging();
        try
        {
            await TestUtil.WaitUntil(() => vm.SummaryText == "Best 25 ms · Average 25 ms");

            vm.SelectedCategory = Category(vm, "Beta");
            Assert.Equal("Measuring…", vm.SummaryText);

            vm.SelectedCategory = Category(vm, "Alpha");
            Assert.Equal("Best 25 ms · Average 25 ms", vm.SummaryText);
        }
        finally
        {
            vm.StopPinging();
        }
    }

    [Fact]
    public void Texts_follow_the_language()
    {
        var (vm, _, l) = Create();
        vm.SelectedCategory = Category(vm, "Alpha");

        l.SetLanguage("fa");

        Assert.Equal(l.Format("Servers_Endpoints", 2), vm.EndpointsText);
        Assert.Equal(l["Servers_Measuring"], vm.SummaryText);
    }
}
