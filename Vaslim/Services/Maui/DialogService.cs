namespace Vaslim.Services;

public sealed class DialogService : IDialogService
{
    public Task ShowErrorAsync(string title, string message) =>
        MainThread.InvokeOnMainThreadAsync(async () =>
        {
            if (Shell.Current is { } shell)
                await shell.DisplayAlertAsync(title, message, "OK");
        });

    public Task<string?> ChooseAsync(string title, string cancel, IReadOnlyList<string> options) =>
        MainThread.InvokeOnMainThreadAsync(async () =>
        {
            if (Shell.Current is not { } shell)
                return null;

            string choice = await shell.DisplayActionSheetAsync(title, cancel, null, options.ToArray());
            return choice == cancel ? null : choice;
        });
}
