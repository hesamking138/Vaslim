using System.ComponentModel;
using Vaslim.Models;

namespace Vaslim.Services;

public interface ILocalizationService : INotifyPropertyChanged
{
    /// <summary>Translated text for <paramref name="key"/>. Bindable as <c>{Binding L[Key]}</c>.</summary>
    string this[string key] { get; }

    string Format(string key, params object[] args);

    /// <summary>"en" or "fa".</summary>
    string CurrentLanguage { get; }

    FlowDirection FlowDirection { get; }

    IReadOnlyList<LanguageOption> Languages { get; }

    void SetLanguage(string code);

    event EventHandler? LanguageChanged;
}
