using Vaslim.Services;

namespace Vaslim.ViewModels;

/// <summary>
/// Text that is re-translated when the language changes: either a resource key (with optional
/// format arguments) or a raw string such as "42 ms" or an IP address.
/// </summary>
public readonly record struct LocText(string? Key, string? Raw = null, object[]? Args = null)
{
    public static LocText Of(string key, params object[] args) =>
        new(key, null, args.Length > 0 ? args : null);

    public static LocText Text(string raw) => new(null, raw);

    public string Resolve(ILocalizationService l) =>
        Key is null ? Raw ?? string.Empty
        : Args is null ? l[Key]
        : l.Format(Key, Args);
}
