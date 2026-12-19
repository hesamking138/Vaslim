namespace Vaslim.Helpers;

public static class VersionFormatter
{
    /// <summary>
    /// Windows packages always report four parts ("1.1.2.0"); show "1.1.2" like Android does.
    /// A non-zero revision ("1.1.2.5") and unparsable text are left alone.
    /// </summary>
    public static string Normalize(string? version)
    {
        if (string.IsNullOrWhiteSpace(version))
            return string.Empty;

        if (Version.TryParse(version, out var parsed) && parsed.Build >= 0 && parsed.Revision == 0)
            return $"{parsed.Major}.{parsed.Minor}.{parsed.Build}";

        return version;
    }
}
