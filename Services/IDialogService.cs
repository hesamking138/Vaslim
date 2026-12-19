namespace Vaslim.Services;

/// <summary>Lets ViewModels show dialogs without touching a Page.</summary>
public interface IDialogService
{
    Task ShowErrorAsync(string title, string message);

    /// <summary>Shows a pick list; returns the chosen entry, or null when cancelled.</summary>
    Task<string?> ChooseAsync(string title, string cancel, IReadOnlyList<string> options);
}
