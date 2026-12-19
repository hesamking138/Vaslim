using Vaslim.Services;

namespace Vaslim.ViewModels;

/// <summary>Base for ViewModels that show translated text. XAML binds to <c>L[Key]</c>.</summary>
public abstract class LocalizedViewModel : ObservableObject
{
    protected LocalizedViewModel(ILocalizationService localization)
    {
        L = localization;
        L.LanguageChanged += (_, _) => OnLanguageChanged();
    }

    public ILocalizationService L { get; }

    /// <summary>Raise PropertyChanged here for every computed property that contains translated text.</summary>
    protected virtual void OnLanguageChanged() { }
}
