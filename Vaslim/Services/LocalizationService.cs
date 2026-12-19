using System.ComponentModel;
using System.Globalization;
using Vaslim.Localization;
using Vaslim.Models;

namespace Vaslim.Services;

public sealed class LocalizationService : ILocalizationService
{
    private const string PreferenceKey = "app_language";

    private readonly IPreferencesStore _preferences;
    private string _language;

    public LocalizationService(IPreferencesStore preferences)
    {
        _preferences = preferences;
        string device = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "fa" ? "fa" : "en";
        _language = Normalize(_preferences.Get(PreferenceKey, device));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public event EventHandler? LanguageChanged;

    public IReadOnlyList<LanguageOption> Languages { get; } = new List<LanguageOption>
    {
        new("en", "English", "English"),
        new("fa", "فارسی", "Persian"),
    };

    public string CurrentLanguage => _language;

    public FlowDirection FlowDirection =>
        _language == "fa" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

    public string this[string key] => Strings.Get(_language, key);

    public string Format(string key, params object[] args) =>
        string.Format(CultureInfo.InvariantCulture, this[key], args);

    public void SetLanguage(string code)
    {
        code = Normalize(code);
        if (code == _language)
            return;

        _language = code;
        _preferences.Set(PreferenceKey, code);

        // "Item[]" refreshes every {Binding L[Key]}; the empty name covers anything else.
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CurrentLanguage)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(FlowDirection)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
        LanguageChanged?.Invoke(this, EventArgs.Empty);
    }

    private static string Normalize(string code) => Strings.Tables.ContainsKey(code) ? code : "en";
}
