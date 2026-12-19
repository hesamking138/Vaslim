using System.Text.RegularExpressions;
using Vaslim.Localization;
using Vaslim.Services;

namespace Vaslim.Tests;

public class StringsTests
{
    private static IReadOnlyDictionary<string, string> Table(string lang) => Strings.Tables[lang];

    [Fact]
    public void English_and_Farsi_define_exactly_the_same_keys()
    {
        var en = Table("en").Keys.ToHashSet();
        var fa = Table("fa").Keys.ToHashSet();

        Assert.Empty(en.Except(fa));   // missing in Farsi
        Assert.Empty(fa.Except(en));   // missing in English
    }

    [Fact]
    public void Placeholders_match_between_languages()
    {
        foreach (var (key, english) in Table("en"))
        {
            var inEnglish = Regex.Matches(english, @"\{\d+\}").Select(m => m.Value).OrderBy(x => x).ToList();
            var inFarsi = Regex.Matches(Table("fa")[key], @"\{\d+\}").Select(m => m.Value).OrderBy(x => x).ToList();

            Assert.True(inEnglish.SequenceEqual(inFarsi), $"Placeholders differ for key '{key}'.");
        }
    }

    [Fact]
    public void No_text_is_blank()
    {
        foreach (var language in Strings.Tables.Keys)
            foreach (var (key, text) in Table(language))
                Assert.False(string.IsNullOrWhiteSpace(text), $"'{key}' is blank in '{language}'.");
    }

    [Fact]
    public void Unknown_key_returns_the_key_itself()
    {
        Assert.Equal("Does_Not_Exist", Strings.Get("en", "Does_Not_Exist"));
    }

    [Fact]
    public void Unknown_language_falls_back_to_English()
    {
        Assert.Equal(Table("en")["Nav_Settings"], Strings.Get("de", "Nav_Settings"));
    }
}

public class LocalizationServiceTests
{
    [Fact]
    public void Uses_the_stored_language()
    {
        var l = TestUtil.Localization("fa");

        Assert.Equal("fa", l.CurrentLanguage);
        Assert.Equal(FlowDirection.RightToLeft, l.FlowDirection);
        Assert.Equal(Strings.Get("fa", "Nav_Settings"), l["Nav_Settings"]);
    }

    [Fact]
    public void An_unknown_stored_language_falls_back_to_English()
    {
        var l = TestUtil.Localization("xx");

        Assert.Equal("en", l.CurrentLanguage);
        Assert.Equal(FlowDirection.LeftToRight, l.FlowDirection);
    }

    [Fact]
    public void SetLanguage_saves_notifies_and_flips_the_layout_direction()
    {
        var store = new FakePreferencesStore();
        store.Data["app_language"] = "en";
        var l = new LocalizationService(store);

        var changed = new List<string?>();
        int languageChanged = 0;
        l.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
        l.LanguageChanged += (_, _) => languageChanged++;

        l.SetLanguage("fa");

        Assert.Equal("fa", store.Data["app_language"]);
        Assert.Equal(FlowDirection.RightToLeft, l.FlowDirection);
        Assert.Contains("Item[]", changed);                 // refreshes every {Binding L[Key]}
        Assert.Contains(nameof(ILocalizationService.FlowDirection), changed);
        Assert.Equal(1, languageChanged);
    }

    [Fact]
    public void SetLanguage_to_the_current_language_does_nothing()
    {
        var l = TestUtil.Localization("en");
        int raised = 0;
        l.LanguageChanged += (_, _) => raised++;

        l.SetLanguage("en");

        Assert.Equal(0, raised);
    }

    [Fact]
    public void SetLanguage_with_an_unknown_code_switches_to_English()
    {
        var l = TestUtil.Localization("fa");

        l.SetLanguage("zz");

        Assert.Equal("en", l.CurrentLanguage);
    }

    [Fact]
    public void Format_fills_placeholders_in_the_current_language()
    {
        var l = TestUtil.Localization("en");
        Assert.Equal("3 of 14 online", l.Format("Monitor_Summary", 3, 14));

        l.SetLanguage("fa");
        Assert.Equal(string.Format(Strings.Get("fa", "Monitor_Summary"), 3, 14), l.Format("Monitor_Summary", 3, 14));
    }

    [Fact]
    public void Offers_English_and_Farsi()
    {
        var l = TestUtil.Localization();

        Assert.Equal(new[] { "en", "fa" }, l.Languages.Select(x => x.Code));
    }
}
