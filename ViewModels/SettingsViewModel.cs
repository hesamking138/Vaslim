using Vaslim.Models;
using Vaslim.Services;

namespace Vaslim.ViewModels;

public sealed class SettingsViewModel : LocalizedViewModel
{
    public SettingsViewModel(ILocalizationService localization) : base(localization)
    {
    }

    public IReadOnlyList<LanguageOption> Languages => L.Languages;

    /// <summary>Changing this switches the app language (and layout direction) immediately.</summary>
    public LanguageOption? SelectedLanguage
    {
        get => L.Languages.FirstOrDefault(l => l.Code == L.CurrentLanguage);
        set
        {
            if (value is null || value.Code == L.CurrentLanguage)
                return;

            L.SetLanguage(value.Code);
            OnPropertyChanged();
        }
    }

    /// <summary>Height for the (non-scrolling) language list inside the page ScrollView.</summary>
    public double LanguageListHeight => L.Languages.Count * 78;

    public string VersionText => $"{L["Settings_Version"]} {AppInfo.Current.VersionString}";

    public string AppName => AppInfo.Current.Name;

    protected override void OnLanguageChanged() => OnPropertyChanged(nameof(VersionText));
}
