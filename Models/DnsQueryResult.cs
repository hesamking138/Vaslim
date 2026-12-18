namespace Vaslim.Models;

/// <param name="Responded">A valid DNS reply came back over UDP (even if it held no address).</param>
/// <param name="Address">First A record, if any.</param>
/// <param name="LatencyMs">Round-trip time of the query.</param>
public sealed record DnsQueryResult(bool Responded, string? Address, long LatencyMs);
