using Vaslim.Services;
using Vaslim.ViewModels;

namespace Vaslim.Tests;

public class SettingsViewModelTests
{
    private static (SettingsViewModel Vm, LocalizationService L, FakePreferencesStore Store) Create(string language = "en")
    {
        var store = new FakePreferencesStore();
        store.Data["app_language"] = language;
        var l = new LocalizationService(store);
        return (new SettingsViewModel(l, new FakeAppInfo()), l, store);
    }

    [Fact]
    public void Lists_the_languages_with_the_current_one_selected()
    {
        var (vm, _, _) = Create("fa");

        Assert.Equal(new[] { "en", "fa" }, vm.Languages.Select(l => l.Code));
        Assert.Equal("fa", vm.SelectedLanguage?.Code);
        Assert.Equal("فارسی", vm.SelectedLanguage?.NativeName);
    }

    [Fact]
    public void Choosing_a_language_switches_the_app_and_saves_it()
    {
        var (vm, l, store) = Create("en");
        var changed = new List<string?>();
        vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        vm.SelectedLanguage = vm.Languages.Single(x => x.Code == "fa");

        Assert.Equal("fa", l.CurrentLanguage);
        Assert.Equal("fa", store.Data["app_language"]);
        Assert.Contains(nameof(SettingsViewModel.SelectedLanguage), changed);
    }

    [Fact]
    public void Choosing_the_current_language_or_nothing_changes_nothing()
    {
        var (vm, l, _) = Create("en");

        vm.SelectedLanguage = vm.Languages.Single(x => x.Code == "en");
        vm.SelectedLanguage = null;

        Assert.Equal("en", l.CurrentLanguage);
    }

    [Fact]
    public void Shows_the_app_name_and_a_translated_version_label()
    {
        var (vm, l, _) = Create("en");

        Assert.Equal("Vaslim?", vm.AppName);
        Assert.Equal("Version 1.1.2", vm.VersionText);

        l.SetLanguage("fa");
        Assert.Equal($"{l["Settings_Version"]} 1.1.2", vm.VersionText);
    }

    [Fact]
    public void The_language_list_height_grows_with_the_number_of_languages()
    {
        var (vm, l, _) = Create();

        Assert.Equal(l.Languages.Count * 78, vm.LanguageListHeight);
    }
}
