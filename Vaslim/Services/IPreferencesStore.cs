namespace Vaslim.Services;

/// <summary>Tiny key/value store for user settings.</summary>
public interface IPreferencesStore
{
    string Get(string key, string defaultValue);
    void Set(string key, string value);
}
