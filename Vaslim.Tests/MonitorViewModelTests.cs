using Vaslim.Helpers;
using Vaslim.ViewModels;

namespace Vaslim.Tests;

public class MonitorViewModelTests
{
    [Fact]
    public void Says_checking_before_the_first_poll()
    {
        var vm = new MonitorViewModel(new FakeSiteMonitorService(), TestUtil.Localization());

        Assert.Equal("Checking…", vm.SummaryText);
        Assert.Equal(AppColors.Running, vm.SummaryColor);
        Assert.All(vm.Sites, s => Assert.Equal(SiteState.Unknown, s.State));
    }

    [Fact]
    public void Sites_get_a_readable_host()
    {
        var vm = new MonitorViewModel(new FakeSiteMonitorService(("Alpha", true)), TestUtil.Localization());

        Assert.Equal("alpha.test", vm.Sites.Single().Host);
    }

    [Fact]
    public async Task Mixed_results_give_a_warning_summary()
    {
        var vm = new MonitorViewModel(
            new FakeSiteMonitorService(("A", true), ("B", false), ("C", true)), TestUtil.Localization());

        vm.Start();
        try
        {
            await TestUtil.WaitUntil(() => vm.SummaryText == "2 of 3 online");

            Assert.Equal(AppColors.Warn, vm.SummaryColor);
            Assert.Equal(SiteState.Offline, vm.Sites.Single(s => s.Name == "B").State);
            Assert.Equal(AppColors.Bad, vm.Sites.Single(s => s.Name == "B").StatusColor);
            Assert.Equal("Online", vm.Sites.Single(s => s.Name == "A").StatusText);
        }
        finally
        {
            vm.Stop();
        }
    }

    [Fact]
    public async Task All_online_is_green_and_all_offline_is_red()
    {
        var up = new MonitorViewModel(new FakeSiteMonitorService(("A", true), ("B", true)), TestUtil.Localization());
        var down = new MonitorViewModel(new FakeSiteMonitorService(("A", false), ("B", false)), TestUtil.Localization());

        up.Start();
        down.Start();
        try
        {
            await TestUtil.WaitUntil(() => up.SummaryText == "2 of 2 online" && down.SummaryText == "0 of 2 online");

            Assert.Equal(AppColors.Good, up.SummaryColor);
            Assert.Equal(AppColors.Bad, down.SummaryColor);
        }
        finally
        {
            up.Stop();
            down.Stop();
        }
    }

    [Fact]
    public async Task Start_is_idempotent_and_polls_each_site_once_per_round()
    {
        var service = new FakeSiteMonitorService();
        var vm = new MonitorViewModel(service, TestUtil.Localization());

        vm.Start();
        vm.Start();
        vm.Start();
        try
        {
            await TestUtil.WaitUntil(() => service.Calls >= service.Sites.Count);
            await Task.Delay(150);

            Assert.Equal(service.Sites.Count, service.Calls);   // next round is 30 s away
        }
        finally
        {
            vm.Stop();
        }
    }

    [Fact]
    public async Task Texts_follow_the_language()
    {
        var l = TestUtil.Localization("en");
        var vm = new MonitorViewModel(new FakeSiteMonitorService(("A", true), ("B", true)), l);

        vm.Start();
        try
        {
            await TestUtil.WaitUntil(() => vm.SummaryText == "2 of 2 online");

            var changed = new List<string?>();
            vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
            l.SetLanguage("fa");

            Assert.Contains(nameof(MonitorViewModel.SummaryText), changed);
            Assert.Equal(l.Format("Monitor_Summary", 2, 2), vm.SummaryText);
            Assert.Equal(l["Monitor_Online"], vm.Sites[0].StatusText);
        }
        finally
        {
            vm.Stop();
        }
    }
}
