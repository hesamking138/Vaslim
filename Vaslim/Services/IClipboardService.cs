namespace Vaslim.Services;

public interface IClipboardService
{
    Task SetTextAsync(string text);
}
