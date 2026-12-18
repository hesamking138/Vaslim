using System.Net;
using System.Text;

namespace Vaslim.Services;

/// <summary>Just enough of RFC 1035 to send an "A" query and read the first IPv4 answer.</summary>
internal static class DnsPacket
{
    public static byte[] BuildQuery(string host, ushort id)
    {
        var bytes = new List<byte>(32 + host.Length)
        {
            (byte)(id >> 8), (byte)(id & 0xFF),
            0x01, 0x00,             // flags: standard query, recursion desired
            0x00, 0x01,             // QDCOUNT = 1
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00
        };

        foreach (var label in host.TrimEnd('.').Split('.'))
        {
            var raw = Encoding.ASCII.GetBytes(label);
            bytes.Add((byte)raw.Length);
            bytes.AddRange(raw);
        }

        bytes.Add(0x00);            // end of name
        bytes.AddRange(new byte[] { 0x00, 0x01, 0x00, 0x01 }); // QTYPE=A, QCLASS=IN
        return bytes.ToArray();
    }

    /// <summary>Returns false when the packet is not a valid reply to <paramref name="id"/>.</summary>
    public static bool TryParseReply(byte[] data, ushort id, out string? address)
    {
        address = null;
        try
        {
            if (data.Length < 12) return false;
            if (((data[0] << 8) | data[1]) != id) return false;

            int flags = (data[2] << 8) | data[3];
            if ((flags & 0x8000) == 0) return false;          // not a response

            int rcode = flags & 0x000F;
            int questions = (data[4] << 8) | data[5];
            int answers = (data[6] << 8) | data[7];

            int pos = 12;
            for (int q = 0; q < questions; q++)
            {
                SkipName(data, ref pos);
                pos += 4;
            }

            if (rcode != 0) return true;                       // valid reply, but no usable answer

            for (int a = 0; a < answers; a++)
            {
                SkipName(data, ref pos);
                int type = (data[pos] << 8) | data[pos + 1];
                int rdLength = (data[pos + 8] << 8) | data[pos + 9];
                pos += 10;

                if (type == 1 && rdLength == 4)
                {
                    address = new IPAddress(new[] { data[pos], data[pos + 1], data[pos + 2], data[pos + 3] }).ToString();
                    return true;
                }

                pos += rdLength;
            }

            return true;
        }
        catch (IndexOutOfRangeException)
        {
            return false;
        }
    }

    private static void SkipName(byte[] data, ref int pos)
    {
        while (true)
        {
            byte len = data[pos];
            if ((len & 0xC0) == 0xC0) { pos += 2; return; }   // compression pointer
            pos++;
            if (len == 0) return;
            pos += len;
        }
    }
}
