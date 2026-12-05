namespace PersonalSolitaire.Services;

/// <summary>Preferences remembered between runs.</summary>
public sealed class AppSettings
{
    /// <summary>The game selected on the menu last time.</summary>
    public string? LastGameId { get; set; }

    public bool KlondikeDrawThree { get; set; }

    public WindowPlacement? Window { get; set; }
}

/// <summary>The main window's normal (restored) position and size, and whether it was maximized.</summary>
public sealed record WindowPlacement(double Left, double Top, double Width, double Height, bool IsMaximized);

public sealed class SettingsService
{
    private readonly JsonFileStore<AppSettings> _store;

    public SettingsService(JsonFileStore<AppSettings> store)
    {
        _store = store;
        Current = store.Load();
    }

    public AppSettings Current { get; }

    public void Save() => _store.Save(Current);
}
