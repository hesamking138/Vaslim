using Vaslim.Helpers;

namespace Vaslim.Services;

public sealed class MauiAppInfoService : IAppInfoService
{
    private const string FallbackName = "Vaslim?";

    public string Name
    {
        get
        {
            // On Windows the name comes from Package.appxmanifest; an unreplaced "$token$" must never reach the UI.
            string name = AppInfo.Current.Name;
            return string.IsNullOrWhiteSpace(name) || name.Contains('$') ? FallbackName : name;
        }
    }

    public string Version => VersionFormatter.Normalize(AppInfo.Current.VersionString);
}
