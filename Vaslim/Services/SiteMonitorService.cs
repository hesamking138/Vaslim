using Vaslim.Models;

namespace Vaslim.Services;

public sealed class SiteMonitorService : ISiteMonitorService
{
    private readonly HttpClient _http;
    private readonly ITrafficCounter _traffic;

    public SiteMonitorService(HttpClient http, ITrafficCounter traffic)
    {
        _http = http;
        _traffic = traffic;
    }

    public IReadOnlyList<MonitoredSite> Sites { get; } = new List<MonitoredSite>
    {
        new("Google", "https://www.google.com/"),
        new("GitHub", "https://github.com/"),
        new("YouTube", "https://www.youtube.com/"),
        new("ChatGPT", "https://chatgpt.com/"),
        new("Spotify", "https://open.spotify.com/"),
        new("Twitter (X)", "https://twitter.com/"),
        new("Time.ir", "https://www.time.ir/"),
        new("Steam", "https://store.steampowered.com/"),
        new("Telegram", "https://web.telegram.org/"),
        new("Reddit", "https://www.reddit.com/"),
        new("Discord", "https://www.discord.com/"),
        new("TikTok", "https://www.tiktok.com/"),
        new("WhatsApp", "https://web.whatsapp.com/"),
        new("Instagram", "https://www.instagram.com/"),
    };

    public async Task<bool> IsAliveAsync(string url, CancellationToken ct = default)
    {
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(5));
            using var response = await _http.GetAsync(url, cts.Token);
            _traffic.Record(1024); // rough estimate for the header exchange
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }
}
