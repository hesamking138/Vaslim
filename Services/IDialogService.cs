namespace Vaslim.Services;

/// <summary>Lets ViewModels show alerts without touching a Page.</summary>
public interface IDialogService
{
    Task ShowErrorAsync(string title, string message);
}
