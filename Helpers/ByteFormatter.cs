namespace Vaslim.Helpers;

public static class ByteFormatter
{
    private static readonly string[] Suffixes = { "B", "KB", "MB", "GB", "TB" };

    public static string Format(long bytes)
    {
        double value = bytes;
        int i = 0;
        while (value >= 1024 && i < Suffixes.Length - 1)
        {
            value /= 1024;
            i++;
        }
        return i == 0 ? $"{value:F0} {Suffixes[i]}" : $"{value:F1} {Suffixes[i]}";
    }
}
