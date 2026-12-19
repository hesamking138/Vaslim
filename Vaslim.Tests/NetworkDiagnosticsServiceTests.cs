using System.Net;
using System.Net.Sockets;
using Vaslim.Services;

namespace Vaslim.Tests;

public class NetworkDiagnosticsServiceTests
{
    private static NetworkDiagnosticsService CreateService(TrafficCounter traffic) =>
        new(new HttpClient(), new PingService(), traffic);

    /// <summary>One-shot UDP server on the loopback interface. Returning null from <paramref name="respond"/> means "stay silent".</summary>
    private static UdpClient StartServer(Func<byte[], byte[]?> respond, out int port)
    {
        var server = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        port = ((IPEndPoint)server.Client.LocalEndPoint!).Port;

        _ = Task.Run(async () =>
        {
            try
            {
                var request = await server.ReceiveAsync();
                var reply = respond(request.Buffer);
                if (reply is not null)
                    await server.SendAsync(reply, reply.Length, request.RemoteEndPoint);
            }
            catch (ObjectDisposedException) { }
            catch (SocketException) { }
        });

        return server;
    }

    [Fact]
    public async Task QueryDns_reads_the_answer_and_counts_the_traffic()
    {
        var traffic = new TrafficCounter();
        using var server = StartServer(
            query => DnsTestPackets.Reply(query, DnsTestPackets.StandardReply, DnsTestPackets.ARecord(1, 2, 3, 4)),
            out int port);

        var result = await CreateService(traffic).QueryDnsAsync("127.0.0.1", "example.com", port, TimeSpan.FromSeconds(3));

        Assert.True(result.Responded);
        Assert.Equal("1.2.3.4", result.Address);
        Assert.True(result.LatencyMs >= 0);
        Assert.True(traffic.TotalBytes > 0);
    }

    [Fact]
    public async Task QueryDns_reports_a_reply_without_address_as_responded()
    {
        using var server = StartServer(
            query => DnsTestPackets.Reply(query, 0x8183),   // NXDOMAIN
            out int port);

        var result = await CreateService(new TrafficCounter())
            .QueryDnsAsync("127.0.0.1", "nope.invalid", port, TimeSpan.FromSeconds(3));

        Assert.True(result.Responded);
        Assert.Null(result.Address);
    }

    [Fact]
    public async Task QueryDns_fails_when_the_server_stays_silent()
    {
        using var server = StartServer(_ => null, out int port);

        var result = await CreateService(new TrafficCounter())
            .QueryDnsAsync("127.0.0.1", "example.com", port, TimeSpan.FromMilliseconds(200));

        Assert.False(result.Responded);
        Assert.Null(result.Address);
    }

    [Fact]
    public async Task QueryDns_fails_when_the_reply_is_garbage()
    {
        using var server = StartServer(_ => new byte[] { 1, 2, 3, 4, 5 }, out int port);

        var result = await CreateService(new TrafficCounter())
            .QueryDnsAsync("127.0.0.1", "example.com", port, TimeSpan.FromSeconds(3));

        Assert.False(result.Responded);
    }

    [Fact]
    public async Task QueryDns_fails_for_an_invalid_server_address()
    {
        var result = await CreateService(new TrafficCounter())
            .QueryDnsAsync("not-an-ip", "example.com", 53, TimeSpan.FromMilliseconds(200));

        Assert.False(result.Responded);
    }
}
