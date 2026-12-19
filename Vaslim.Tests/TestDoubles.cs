using Vaslim.Models;
using Vaslim.Services;

namespace Vaslim.Tests;

internal sealed class FakePreferencesStore : IPreferencesStore
{
    public Dictionary<string, string> Data { get; } = new();

    public string Get(string key, string defaultValue) => Data.TryGetValue(key, out var v) ? v : defaultValue;

    public void Set(string key, string value) => Data[key] = value;
}

internal sealed class ImmediateDispatcher : IUiDispatcher
{
    public void Post(Action action) => action();
}

internal sealed class FakeClipboard : IClipboardService
{
    public string? Text { get; private set; }
    public int Calls { get; private set; }

    public Task SetTextAsync(string text)
    {
        Text = text;
        Calls++;
        return Task.CompletedTask;
    }
}

internal sealed class FakeAppInfo : IAppInfoService
{
    public string Name => "Vaslim?";
    public string Version => "1.1.2";
}

internal sealed class FakeDialogService : IDialogService
{
    public List<(string Title, string Message)> Errors { get; } = new();
    public string? ChooseResult { get; set; }
    public List<string> LastOptions { get; } = new();

    public Task ShowErrorAsync(string title, string message)
    {
        Errors.Add((title, message));
        return Task.CompletedTask;
    }

    public Task<string?> ChooseAsync(string title, string cancel, IReadOnlyList<string> options)
    {
        LastOptions.Clear();
        LastOptions.AddRange(options);
        return Task.FromResult(ChooseResult);
    }
}

/// <summary>A clock that always says the same time, in UTC.</summary>
internal sealed class FixedTimeProvider : TimeProvider
{
    private readonly DateTimeOffset _now;

    public FixedTimeProvider(DateTimeOffset now) => _now = now;

    public override DateTimeOffset GetUtcNow() => _now;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}

internal sealed class FakeSiteMonitorService : ISiteMonitorService
{
    public FakeSiteMonitorService(params (string Name, bool Alive)[] sites)
    {
        if (sites.Length == 0)
            sites = new[] { ("A", true), ("B", true), ("C", true) };

        Sites = sites.Select(s => new MonitoredSite(s.Name, $"https://{s.Name.ToLowerInvariant()}.test/")).ToList();
        _alive = sites.ToDictionary(s => $"https://{s.Name.ToLowerInvariant()}.test/", s => s.Alive);
    }

    private readonly Dictionary<string, bool> _alive;
    private int _calls;

    public IReadOnlyList<MonitoredSite> Sites { get; }

    public int Calls => Volatile.Read(ref _calls);

    public Task<bool> IsAliveAsync(string url, CancellationToken ct = default)
    {
        Interlocked.Increment(ref _calls);
        return Task.FromResult(_alive[url]);
    }
}

internal sealed class FakePingService : IPingService
{
    private int _calls;

    public Func<string, long> Handler { get; set; } = _ => 20;

    public int Calls => Volatile.Read(ref _calls);

    public Task<long> PingAsync(string host, int timeoutMs = 2000)
    {
        Interlocked.Increment(ref _calls);
        return Task.FromResult(Handler(host));
    }
}

internal sealed class FakeGameCatalog : IGameCatalog
{
    public IReadOnlyList<GameCategory> GetCategories() => new List<GameCategory>
    {
        new("Alpha", new List<GameServer>
        {
            new("Alpha One", "EU", "a1.test"),
            new("Alpha Two", "NA", "a2.test"),
        }),
        new("Beta", new List<GameServer>
        {
            new("Beta One", "AS", "b1.test"),
        }),
    };
}

/// <summary>Scriptable stand-in for the real network probes.</summary>
internal sealed class FakeDiagnostics : INetworkDiagnosticsService
{
    public SpeedTestResult Speed { get; set; } = new(true, 93.46, 41.04);
    public long PingResult { get; set; } = 24;
    public bool TcpOpen { get; set; } = true;
    public DnsQueryResult Dns { get; set; } = new(true, "142.250.1.1", 31);
    public string? PublicIp { get; set; } = "203.0.113.7";
    public string? LocalIp { get; set; } = "192.168.1.20";

    public Exception? ThrowOnPing { get; set; }
    public TaskCompletionSource? SpeedGate { get; set; }

    public List<string> PingHosts { get; } = new();
    public List<(string Server, string Host)> DnsQueries { get; } = new();

    public async Task<SpeedTestResult> RunSpeedTestAsync(CancellationToken ct = default)
    {
        if (SpeedGate is not null)
            await SpeedGate.Task;
        return Speed;
    }

    public Task<long> PingAsync(string host)
    {
        PingHosts.Add(host);
        if (ThrowOnPing is not null)
            throw ThrowOnPing;
        return Task.FromResult(PingResult);
    }

    public Task<bool> CheckTcpPortAsync(string host, int port) => Task.FromResult(TcpOpen);

    public Task<DnsQueryResult> QueryDnsAsync(string dnsServer, string host)
    {
        DnsQueries.Add((dnsServer, host));
        return Task.FromResult(Dns);
    }

    public Task<string?> GetPublicIpAsync() => Task.FromResult(PublicIp);

    public string? GetLocalIp() => LocalIp;
}

internal static class TestUtil
{
    /// <summary>Polls until <paramref name="condition"/> is true; fails the test after the timeout.</summary>
    public static async Task WaitUntil(Func<bool> condition, int timeoutMs = 5000)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (!condition())
        {
            if (DateTime.UtcNow > deadline)
                throw new TimeoutException("Condition was not met in time.");
            await Task.Delay(10);
        }
    }

    public static Vaslim.Services.LocalizationService Localization(string language = "en")
    {
        var store = new FakePreferencesStore();
        store.Data["app_language"] = language;
        return new Vaslim.Services.LocalizationService(store);
    }
}

/// <summary>Builds DNS wire-format packets for tests.</summary>
internal static class DnsTestPackets
{
    /// <summary>A reply to <paramref name="query"/> carrying the given answer records (already encoded).</summary>
    public static byte[] Reply(byte[] query, ushort flags, params byte[][] answers)
    {
        var bytes = new List<byte>
        {
            query[0], query[1],
            (byte)(flags >> 8), (byte)(flags & 0xFF),
            0x00, 0x01,                                   // QDCOUNT
            (byte)(answers.Length >> 8), (byte)answers.Length, // ANCOUNT
            0x00, 0x00, 0x00, 0x00
        };
        bytes.AddRange(query.Skip(12));                   // echo the question
        foreach (var answer in answers)
            bytes.AddRange(answer);
        return bytes.ToArray();
    }

    /// <summary>Answer record that names the question via a compression pointer.</summary>
    public static byte[] Record(ushort type, params byte[] rdata)
    {
        var bytes = new List<byte>
        {
            0xC0, 0x0C,                                   // name: pointer to offset 12
            (byte)(type >> 8), (byte)type,
            0x00, 0x01,                                   // class IN
            0x00, 0x00, 0x00, 0x3C,                       // TTL 60
            (byte)(rdata.Length >> 8), (byte)rdata.Length
        };
        bytes.AddRange(rdata);
        return bytes.ToArray();
    }

    public static byte[] ARecord(params byte[] ip) => Record(1, ip);

    public const ushort StandardReply = 0x8180;           // QR, RD, RA, no error
}
