namespace Vaslim.Services;

/// <summary>Running total of all app-initiated network traffic.</summary>
public interface ITrafficCounter
{
    long TotalBytes { get; }

    /// <summary>Raised on whatever thread called <see cref="Record"/>.</summary>
    event EventHandler? Changed;

    void Record(long bytes);
}
