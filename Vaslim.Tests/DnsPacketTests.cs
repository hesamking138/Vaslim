using Vaslim.Services;

namespace Vaslim.Tests;

public class DnsPacketTests
{
    [Fact]
    public void BuildQuery_produces_a_standard_A_query()
    {
        byte[] query = DnsPacket.BuildQuery("google.com", 0x1234);

        byte[] expected =
        {
            0x12, 0x34,             // id
            0x01, 0x00,             // flags: recursion desired
            0x00, 0x01,             // one question
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
            6, (byte)'g', (byte)'o', (byte)'o', (byte)'g', (byte)'l', (byte)'e',
            3, (byte)'c', (byte)'o', (byte)'m',
            0,                      // end of name
            0x00, 0x01,             // type A
            0x00, 0x01              // class IN
        };

        Assert.Equal(expected, query);
    }

    [Fact]
    public void BuildQuery_ignores_a_trailing_dot()
    {
        Assert.Equal(DnsPacket.BuildQuery("example.org", 7), DnsPacket.BuildQuery("example.org.", 7));
    }

    [Fact]
    public void TryParseReply_returns_the_first_A_record()
    {
        byte[] query = DnsPacket.BuildQuery("google.com", 0x1234);
        byte[] reply = DnsTestPackets.Reply(query, DnsTestPackets.StandardReply,
            DnsTestPackets.ARecord(142, 250, 1, 1));

        Assert.True(DnsPacket.TryParseReply(reply, 0x1234, out var address));
        Assert.Equal("142.250.1.1", address);
    }

    [Fact]
    public void TryParseReply_skips_non_A_records_such_as_CNAME()
    {
        byte[] query = DnsPacket.BuildQuery("www.example.com", 99);
        byte[] reply = DnsTestPackets.Reply(query, DnsTestPackets.StandardReply,
            DnsTestPackets.Record(5, 1, (byte)'x', 0),   // CNAME with a few bytes of data
            DnsTestPackets.ARecord(93, 184, 216, 34));

        Assert.True(DnsPacket.TryParseReply(reply, 99, out var address));
        Assert.Equal("93.184.216.34", address);
    }

    [Fact]
    public void TryParseReply_is_valid_but_empty_when_there_are_no_answers()
    {
        byte[] query = DnsPacket.BuildQuery("example.com", 5);
        byte[] reply = DnsTestPackets.Reply(query, DnsTestPackets.StandardReply);

        Assert.True(DnsPacket.TryParseReply(reply, 5, out var address));
        Assert.Null(address);
    }

    [Fact]
    public void TryParseReply_treats_NXDOMAIN_as_a_valid_reply_without_address()
    {
        byte[] query = DnsPacket.BuildQuery("nope.invalid", 5);
        byte[] reply = DnsTestPackets.Reply(query, 0x8183); // rcode 3

        Assert.True(DnsPacket.TryParseReply(reply, 5, out var address));
        Assert.Null(address);
    }

    [Fact]
    public void TryParseReply_rejects_a_reply_with_the_wrong_id()
    {
        byte[] query = DnsPacket.BuildQuery("google.com", 0x1234);
        byte[] reply = DnsTestPackets.Reply(query, DnsTestPackets.StandardReply, DnsTestPackets.ARecord(1, 2, 3, 4));

        Assert.False(DnsPacket.TryParseReply(reply, 0x4321, out var address));
        Assert.Null(address);
    }

    [Fact]
    public void TryParseReply_rejects_a_packet_that_is_not_a_response()
    {
        byte[] query = DnsPacket.BuildQuery("google.com", 1);
        byte[] notAReply = DnsTestPackets.Reply(query, 0x0100, DnsTestPackets.ARecord(1, 2, 3, 4)); // QR bit clear

        Assert.False(DnsPacket.TryParseReply(notAReply, 1, out _));
    }

    [Fact]
    public void TryParseReply_rejects_a_truncated_packet()
    {
        byte[] query = DnsPacket.BuildQuery("google.com", 1);
        byte[] reply = DnsTestPackets.Reply(query, DnsTestPackets.StandardReply, DnsTestPackets.ARecord(1, 2, 3, 4));
        byte[] truncated = reply[..^2];

        Assert.False(DnsPacket.TryParseReply(truncated, 1, out var address));
        Assert.Null(address);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData(11)]
    public void TryParseReply_rejects_packets_shorter_than_a_header(int length)
    {
        Assert.False(DnsPacket.TryParseReply(new byte[length], 0, out _));
    }
}
