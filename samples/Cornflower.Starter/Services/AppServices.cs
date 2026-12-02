using Avalonia;
using Cornflower.Starter.Models;

namespace Cornflower.Starter.Services;

/// <summary>
/// What the whole app shares, made once as it starts: its storage, its settings and its tasks. Pass it to what needs
/// it rather than reaching for a static, so a test can make one over a folder of its own.
/// </summary>
public sealed class AppServices
{
    private readonly Application _app;

    public AppServices(Storage storage, Application app)
    {
        _app = app;
        Storage = storage;
        Settings = storage.LoadSettings();
        Tasks = new TaskList(storage);
    }

    public Storage Storage { get; }

    public AppSettings Settings { get; private set; }

    public TaskList Tasks { get; }

    /// <summary>Puts the settings on the app: called as the app starts, and by every change.</summary>
    public void ApplySettings() => Appearance.Apply(Settings, _app);

    /// <summary>Changes the settings, puts them on the app at once, and saves them.</summary>
    public void ChangeSettings(Action<AppSettings> change)
    {
        change(Settings);
        ApplySettings();
        Storage.SaveSettings(Settings);
    }

    /// <summary>Every setting back to its default.</summary>
    public void ResetSettings()
    {
        Settings = new AppSettings();
        ApplySettings();
        Storage.SaveSettings(Settings);
    }
}
