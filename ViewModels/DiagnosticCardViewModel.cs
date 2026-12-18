namespace Vaslim.ViewModels;

/// <summary>One tile on the Diagnostics page (ICMP, TCP, UDP, DNS, public IP, local IP).</summary>
public sealed class DiagnosticCardViewModel : ObservableObject
{
    private string _value;
    private string _subtitle;

    public DiagnosticCardViewModel(string title, string value, string subtitle, bool isCompact = false)
    {
        Title = title;
        _value = value;
        _subtitle = subtitle;
        IsCompact = isCompact;
    }

    public string Title { get; }

    /// <summary>True for tiles that show long values (IPs) and need a smaller font.</summary>
    public bool IsCompact { get; }

    public string Value
    {
        get => _value;
        set => SetProperty(ref _value, value);
    }

    public string Subtitle
    {
        get => _subtitle;
        set => SetProperty(ref _subtitle, value);
    }
}
