using System.Globalization;

namespace Vaslim.Helpers;

public static class ByteFormatter
{
    private static readonly string[] Suffixes = { "B", "KB", "MB", "GB", "TB" };

    /// <summary>Splits a byte count into a number and a unit, e.g. ("12.4", "MB").</summary>
    public static (string Value, string Unit) Split(long bytes)
    {
        double value = bytes;
        int i = 0;
        while (value >= 1024 && i < Suffixes.Length - 1)
        {
            value /= 1024;
            i++;
        }

        string text = i == 0
            ? value.ToString("F0", CultureInfo.InvariantCulture)
            : value.ToString("F1", CultureInfo.InvariantCulture);
        return (text, Suffixes[i]);
    }
}
