using Avalonia;
using Avalonia.Controls;
using Avalonia.Styling;
using Avalonia.Themes.Simple;
using Avalonia.Threading;
using Cornflower.Starter.Models;
using Cornflower.Starter.Services;
using Cornflower.Starter.Views;
using Cornflower.Themes.Wp81;

namespace Cornflower.Tests.Starter;

/// <summary>
/// The starter app as it starts, for one test: its themes on the application, as its <c>App.axaml</c> puts them, its
/// data in a folder of the test's own, and its settings put on the application. Everything it changes is put back at
/// the end: the themes, the theme variant, the accent and <see cref="Cornflower.Controls.CornflowerConfig"/>, and the
/// folder is deleted. Process-wide, so held only on the UI thread and not across an <c>await</c>.
/// </summary>
internal sealed class StarterScope : IDisposable
{
    private readonly Application _app = Application.Current!;
    private readonly ThemeVariant? _variant;
    private readonly IStyle[] _themes = [new SimpleTheme(), new Wp81Theme()];
    private readonly ConfigScope _config = new();
    private Scene? _scene;

    /// <param name="settings">The settings saved before the app starts, or none for the defaults.</param>
    /// <param name="tasks">The tasks saved before the app starts, or none.</param>
    public StarterScope(AppSettings? settings = null, IEnumerable<TaskItem>? tasks = null)
    {
        Folder = Path.Combine(Path.GetTempPath(), "cornflower-starter-" + Guid.NewGuid().ToString("N"));
        var storage = new Storage(Folder);
        if (settings is not null)
            storage.SaveSettings(settings);
        if (tasks is not null)
            storage.SaveTasks(tasks.ToList());

        _variant = _app.RequestedThemeVariant;
        _app.Styles.AddRange(_themes);
        Services = new AppServices(storage, _app);
        Services.ApplySettings();
    }

    public string Folder { get; }

    public AppServices Services { get; }

    /// <summary>The app's frame, shown in a window at the reference profile with the app's theme variant.</summary>
    public Shell Show()
    {
        var shell = new Shell(Services);
        _scene = new Scene(shell.Root, variant: ThemeVariant.Default, themes: []);
        Dispatcher.UIThread.RunJobs();
        return shell;
    }

    public Window Window => _scene?.Window ?? throw new InvalidOperationException("Show the app first.");

    public void Dispose()
    {
        _scene?.Dispose();
        _app.Resources.Remove(Accents.AccentKey);
        foreach (var theme in _themes)
            _app.Styles.Remove(theme);
        _app.RequestedThemeVariant = _variant;
        _config.Dispose();
        if (Directory.Exists(Folder))
            Directory.Delete(Folder, recursive: true);
    }
}
