using Vaslim.Helpers;
using Vaslim.Services;
using Vaslim.ViewModels;

namespace Vaslim.Tests;

public class ByteFormatterTests
{
    [Theory]
    [InlineData(0L, "0", "B")]
    [InlineData(1023L, "1023", "B")]
    [InlineData(1024L, "1.0", "KB")]
    [InlineData(1536L, "1.5", "KB")]
    [InlineData(1_572_864L, "1.5", "MB")]        // regression: used to show "1.0 MB" because of integer division
    [InlineData(1_610_612_736L, "1.5", "GB")]
    public void Split_scales_to_a_readable_unit(long bytes, string value, string unit)
    {
        Assert.Equal((value, unit), ByteFormatter.Split(bytes));
    }

    [Fact]
    public void Split_stops_at_terabytes()
    {
        long fiveThousandTb = 5L * 1024 * 1024 * 1024 * 1024 * 1024;
        Assert.Equal(("5120.0", "TB"), ByteFormatter.Split(fiveThousandTb));
    }
}

public class VersionFormatterTests
{
    [Theory]
    [InlineData("1.1.2.0", "1.1.2")]    // what Windows reports for the same version
    [InlineData("1.1.2", "1.1.2")]
    [InlineData("2.0.0.0", "2.0.0")]
    [InlineData("1.1.2.5", "1.1.2.5")]  // a real revision is kept
    [InlineData("1.0", "1.0")]
    [InlineData("beta", "beta")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void Normalize_hides_a_zero_fourth_part(string? input, string expected)
    {
        Assert.Equal(expected, VersionFormatter.Normalize(input));
    }
}

public class TrafficCounterTests
{
    [Fact]
    public void Record_accumulates_and_raises_Changed()
    {
        var counter = new TrafficCounter();
        int raised = 0;
        counter.Changed += (_, _) => raised++;

        counter.Record(100);
        counter.Record(28);

        Assert.Equal(128, counter.TotalBytes);
        Assert.Equal(2, raised);
    }
}

public class LocTextTests
{
    [Fact]
    public void Resolve_uses_the_current_language()
    {
        var l = TestUtil.Localization("en");

        Assert.Equal("Timed out", LocText.Of("Common_Timeout").Resolve(l));
        l.SetLanguage("fa");
        Assert.Equal(Vaslim.Localization.Strings.Get("fa", "Common_Timeout"), LocText.Of("Common_Timeout").Resolve(l));
    }

    [Fact]
    public void Resolve_formats_arguments()
    {
        var l = TestUtil.Localization("en");
        Assert.Equal("Reply from 8.8.8.8", LocText.Of("Card_Ping_Reply", "8.8.8.8").Resolve(l));
    }

    [Fact]
    public void Resolve_returns_raw_text_unchanged_in_every_language()
    {
        var l = TestUtil.Localization("fa");
        Assert.Equal("24 ms", LocText.Text("24 ms").Resolve(l));
    }
}

public class AsyncRelayCommandTests
{
    [Fact]
    public async Task Runs_the_action_and_is_disabled_while_running()
    {
        var gate = new TaskCompletionSource();
        int runs = 0;
        var command = new AsyncRelayCommand(async () => { runs++; await gate.Task; });
        var changes = new List<bool>();
        command.CanExecuteChanged += (_, _) => changes.Add(command.CanExecute(null));

        Task running = command.ExecuteAsync();

        Assert.False(command.CanExecute(null));
        Assert.True(command.IsRunning);

        gate.SetResult();
        await running;

        Assert.True(command.CanExecute(null));
        Assert.Equal(1, runs);
        Assert.Equal(new[] { false, true }, changes);
    }

    [Fact]
    public async Task Ignores_a_second_call_while_the_first_is_running()
    {
        var gate = new TaskCompletionSource();
        int runs = 0;
        var command = new AsyncRelayCommand(async () => { runs++; await gate.Task; });

        Task first = command.ExecuteAsync();
        await command.ExecuteAsync();   // returns immediately

        gate.SetResult();
        await first;

        Assert.Equal(1, runs);
    }

    [Fact]
    public async Task Respects_the_canExecute_predicate_and_NotifyCanExecuteChanged()
    {
        bool allowed = false;
        int runs = 0;
        var command = new AsyncRelayCommand(() => { runs++; return Task.CompletedTask; }, () => allowed);
        int notifications = 0;
        command.CanExecuteChanged += (_, _) => notifications++;

        await command.ExecuteAsync();
        Assert.Equal(0, runs);
        Assert.False(command.CanExecute(null));

        allowed = true;
        command.NotifyCanExecuteChanged();
        Assert.Equal(1, notifications);
        Assert.True(command.CanExecute(null));

        await command.ExecuteAsync();
        Assert.Equal(1, runs);
    }

    [Fact]
    public async Task Is_enabled_again_after_the_action_throws()
    {
        var command = new AsyncRelayCommand(() => throw new InvalidOperationException("boom"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => command.ExecuteAsync());

        Assert.True(command.CanExecute(null));
    }
}
