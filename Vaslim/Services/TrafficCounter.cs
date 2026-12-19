namespace Vaslim.Services;

public sealed class TrafficCounter : ITrafficCounter
{
    private long _total;

    public long TotalBytes => Interlocked.Read(ref _total);

    public event EventHandler? Changed;

    public void Record(long bytes)
    {
        Interlocked.Add(ref _total, bytes);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
