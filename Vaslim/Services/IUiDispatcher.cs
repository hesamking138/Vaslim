namespace Vaslim.Services;

/// <summary>Runs an action on the UI thread.</summary>
public interface IUiDispatcher
{
    void Post(Action action);
}
