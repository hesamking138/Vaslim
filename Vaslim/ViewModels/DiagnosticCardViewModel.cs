using Vaslim.Helpers;
using Vaslim.Services;

namespace Vaslim.ViewModels;

public enum CardState { Idle, Running, Ok, Fail }

/// <summary>One tile on the Diagnostics page (ICMP, TCP, UDP, DNS, public IP, local IP).</summary>
public sealed class DiagnosticCardViewModel : ObservableObject
{
    private readonly ILocalizationService _l;
    private readonly string _titleKey;
    private LocText _value;
    private LocText _subtitle;
    private CardState _state = CardState.Idle;

    public DiagnosticCardViewModel(
        ILocalizationService localization,
        string titleKey,
        LocText value,
        LocText subtitle,
        bool isCompact = false)
    {
        _l = localization;
        _titleKey = titleKey;
        _value = value;
        _subtitle = subtitle;
        IsCompact = isCompact;
    }

    /// <summary>True for tiles that show long values (IPs) and need a smaller font.</summary>
    public bool IsCompact { get; }

    public string Title => _l[_titleKey];
    public string Value => _value.Resolve(_l);
    public string Subtitle => _subtitle.Resolve(_l);

    public Color StateColor => _state switch
    {
        CardState.Running => AppColors.Running,
        CardState.Ok => AppColors.Good,
        CardState.Fail => AppColors.Bad,
        _ => AppColors.Idle
    };

    public void Set(CardState state, LocText value, LocText subtitle)
    {
        _state = state;
        _value = value;
        _subtitle = subtitle;
        OnPropertyChanged(nameof(StateColor));
        OnPropertyChanged(nameof(Value));
        OnPropertyChanged(nameof(Subtitle));
    }

    public void SetRunning() => Set(CardState.Running, LocText.Text("…"), _subtitle);

    /// <summary>Re-evaluates all translated text after a language change.</summary>
    public void Refresh()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Value));
        OnPropertyChanged(nameof(Subtitle));
    }
}
