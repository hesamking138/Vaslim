namespace Vaslim.Services;

public sealed class DialogService : IDialogService
{
    public Task ShowErrorAsync(string message) =>
        MainThread.InvokeOnMainThreadAsync(async () =>
        {
            if (Shell.Current is { } shell)
                await shell.DisplayAlertAsync("Error", message, "OK");
        });
}
