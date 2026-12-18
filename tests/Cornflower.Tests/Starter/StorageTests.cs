using Cornflower.Starter.Models;
using Cornflower.Starter.Services;

namespace Cornflower.Tests.Starter;

/// <summary>
/// The starter's storage: what it saves comes back; a missing file gives the defaults; a bad one keeps all it can and is
/// kept aside before anything is saved over it; and one that can't be opened is never saved over (#340).
/// </summary>
public sealed class StorageTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "cornflower-storage-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void With_No_Files_It_Gives_The_Defaults()
    {
        var storage = new Storage(_folder);

        var settings = storage.LoadSettings();
        Assert.Equal(ThemeChoice.Dark, settings.Theme);
        Assert.Equal("Cornflower", settings.Accent);
        Assert.True(settings.Animations);
        Assert.True(settings.ConfirmDelete);
        Assert.Empty(storage.LoadTasks());
    }

    [Fact]
    public void Settings_Come_Back_As_Saved_With_The_Theme_By_Name()
    {
        var storage = new Storage(_folder);
        storage.SaveSettings(new AppSettings { Theme = ThemeChoice.Light, Accent = "Magenta", Animations = false, ConfirmDelete = false });

        var settings = new Storage(_folder).LoadSettings();
        Assert.Equal(ThemeChoice.Light, settings.Theme);
        Assert.Equal("Magenta", settings.Accent);
        Assert.False(settings.Animations);
        Assert.False(settings.ConfirmDelete);
        // By name, so a reordered enum doesn't change a saved choice.
        Assert.Contains("\"Light\"", File.ReadAllText(Path.Combine(_folder, Storage.SettingsFile)));
    }

    [Fact]
    public void Tasks_Come_Back_As_Saved()
    {
        var due = new DateTimeOffset(2026, 12, 24, 0, 0, 0, TimeSpan.Zero);
        var task = new TaskItem { Title = "wrap presents", Notes = "paper\ntape", Due = due, IsDone = true };
        new Storage(_folder).SaveTasks([task]);

        var back = Assert.Single(new Storage(_folder).LoadTasks());
        Assert.Equal(task.Id, back.Id);
        Assert.Equal("wrap presents", back.Title);
        Assert.Equal("paper\ntape", back.Notes);
        Assert.Equal(due, back.Due);
        Assert.True(back.IsDone);
        Assert.Equal(task.Created, back.Created);
    }

    [Fact]
    public void A_Bad_File_Gives_The_Defaults()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, Storage.SettingsFile), "{ not json");
        File.WriteAllText(Path.Combine(_folder, Storage.TasksFile), "[{");

        var storage = new Storage(_folder);
        Assert.Equal("Cornflower", storage.LoadSettings().Accent);
        Assert.Empty(storage.LoadTasks());
    }

    [Fact]
    public void Values_The_App_Cant_Use_Give_Their_Defaults()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, Storage.SettingsFile), """{ "Theme": 5, "Accent": null }""");
        File.WriteAllText(Path.Combine(_folder, Storage.TasksFile), """[null, { "Title": null, "Notes": null }]""");

        var storage = new Storage(_folder);
        var settings = storage.LoadSettings();
        Assert.Equal(ThemeChoice.Dark, settings.Theme);
        Assert.Equal("Cornflower", settings.Accent);
        var task = Assert.Single(storage.LoadTasks());
        Assert.Equal("", task.Title);
        Assert.Equal("", task.Notes);
    }

    // #340: one value the app can't read cost the whole list, and the next change saved the empty list over the file.
    [Fact]
    public void One_Bad_Value_Among_Fifty_Tasks_Costs_That_Value_Alone_And_The_File_Is_Kept()
    {
        var due = new DateTimeOffset(2026, 12, 24, 0, 0, 0, TimeSpan.Zero);
        new Storage(_folder).SaveTasks([.. Enumerable.Range(0, 50).Select(i => new TaskItem { Title = $"task {i}", Due = due })]);
        var path = Path.Combine(_folder, Storage.TasksFile);
        var json = File.ReadAllText(path);
        var first = json.IndexOf("2026-12-24", StringComparison.Ordinal);
        var bad = json[..first] + "soon" + json[(first + "2026-12-24T00:00:00+00:00".Length)..];
        File.WriteAllText(path, bad);

        var tasks = new TaskList(new Storage(_folder));

        Assert.Equal(50, tasks.ToDo.Count());
        var lost = Assert.Single(tasks.ToDo, t => t.Due is null);
        Assert.Equal("task 0", lost.Title);
        Assert.Equal(bad, File.ReadAllText(Assert.Single(BadCopies())));

        // What was read is the file now: the next start reads all of it, with no second copy.
        Assert.Equal(50, new Storage(_folder).LoadTasks().Count);
        Assert.Single(BadCopies());

        tasks.Save(new TaskItem { Title = "one more" });
        Assert.Equal(51, new Storage(_folder).LoadTasks().Count);
        Assert.Equal(bad, File.ReadAllText(Assert.Single(BadCopies())));
    }

    [Fact]
    public void A_File_That_Isnt_Json_Is_Kept_Before_Anything_Is_Saved_Over_It()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, Storage.TasksFile), "[{ \"Title\": \"cut off");

        var tasks = new TaskList(new Storage(_folder));
        Assert.Empty(tasks.ToDo);
        tasks.Save(new TaskItem { Title = "new" });

        Assert.Equal("[{ \"Title\": \"cut off", File.ReadAllText(Assert.Single(BadCopies())));
        Assert.Equal("new", Assert.Single(new Storage(_folder).LoadTasks()).Title);
    }

    [Fact]
    public void A_Task_That_Isnt_One_Goes_And_The_Rest_Stay()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, Storage.TasksFile), """[{ "Title": "a" }, 5, { "Title": "b", "IsDone": "yes" }]""");

        var tasks = new Storage(_folder).LoadTasks();

        Assert.Equal(["a", "b"], tasks.Select(t => t.Title));
        Assert.False(tasks[1].IsDone);
        Assert.Single(BadCopies());
    }

    // The class says a theme it doesn't know gives that value's default alone; read whole, it gave every default.
    [Fact]
    public void A_Theme_It_Doesnt_Know_Gives_Only_The_Themes_Default()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, Storage.SettingsFile), """{ "Theme": "Sepia", "Accent": "Red", "ConfirmDelete": false }""");

        var settings = new Storage(_folder).LoadSettings();

        Assert.Equal(ThemeChoice.Dark, settings.Theme);
        Assert.Equal("Red", settings.Accent);
        Assert.False(settings.ConfirmDelete);
        Assert.True(settings.Animations);
        Assert.Contains("Sepia", File.ReadAllText(Assert.Single(BadCopies(Storage.SettingsFile))), StringComparison.Ordinal);
    }

    // A file that is there but can't be opened may be fine next time: this run never saves over it.
    [Fact]
    public void A_File_It_Cant_Open_Is_Never_Saved_Over()
    {
        new Storage(_folder).SaveTasks([new TaskItem { Title = "kept" }]);
        var path = Path.Combine(_folder, Storage.TasksFile);
        var before = File.ReadAllBytes(path);

        var storage = new Storage(_folder);
        using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            Assert.Empty(storage.LoadTasks());
        storage.SaveTasks([new TaskItem { Title = "would have replaced it" }]);

        Assert.Equal(before, File.ReadAllBytes(path));
        Assert.Empty(BadCopies());
        Assert.Equal("kept", Assert.Single(new Storage(_folder).LoadTasks()).Title);
    }

    [Fact]
    public void A_Good_File_Is_Never_Copied()
    {
        var storage = new Storage(_folder);
        storage.SaveSettings(new AppSettings { Accent = "Lime" });
        storage.SaveTasks([new TaskItem { Title = "a" }]);

        new Storage(_folder).LoadSettings();
        new Storage(_folder).LoadTasks();

        Assert.Empty(BadCopies(Storage.SettingsFile));
        Assert.Empty(BadCopies());
    }

    // A hand-edited file can name a value twice: read whole, the last one wins, as a stream read gives it; with a bad
    // value as well, taking that out can't be done in a JsonObject with two of one key, so the file is read as unreadable
    // (and kept aside), never thrown from.
    [Fact]
    public void A_Value_Named_Twice_Is_Read_And_With_A_Bad_Value_As_Well_Never_Throws()
    {
        Directory.CreateDirectory(_folder);
        var path = Path.Combine(_folder, Storage.SettingsFile);
        File.WriteAllText(path, """{ "Theme": "Light", "Accent": "Red", "Accent": "Lime" }""");
        var settings = new Storage(_folder).LoadSettings();
        Assert.Equal(ThemeChoice.Light, settings.Theme);
        Assert.Equal("Lime", settings.Accent);
        Assert.Empty(BadCopies(Storage.SettingsFile));

        const string Both = """{ "Theme": "Sepia", "Accent": "Red", "Accent": "Lime" }""";
        File.WriteAllText(path, Both);
        settings = new Storage(_folder).LoadSettings();
        Assert.Equal(ThemeChoice.Dark, settings.Theme);
        Assert.Equal(Both, File.ReadAllText(Assert.Single(BadCopies(Storage.SettingsFile))));
    }

    [Fact]
    public void A_Temporary_File_A_Crash_Left_Goes_When_The_File_Is_Read()
    {
        new Storage(_folder).SaveTasks([new TaskItem { Title = "a" }]);
        File.WriteAllText(Path.Combine(_folder, Storage.TasksFile + ".0123456789abcdef.tmp"), "[{ \"Title\": \"half");

        Assert.Equal("a", Assert.Single(new Storage(_folder).LoadTasks()).Title);

        Assert.Equal([Storage.TasksFile], Directory.GetFiles(_folder).Select(Path.GetFileName));
    }

    private string[] BadCopies(string file = Storage.TasksFile) =>
        Directory.Exists(_folder) ? Directory.GetFiles(_folder, file + ".*.bad") : [];

    [Fact]
    public void A_Save_That_Fails_Doesnt_Throw()
    {
        // A file where the folder should be: nothing can be saved in it.
        File.WriteAllText(_folder, "");
        try
        {
            var storage = new Storage(_folder);
            storage.SaveSettings(new AppSettings());
            storage.SaveTasks([new TaskItem { Title = "a" }]);
            Assert.Empty(storage.LoadTasks());
        }
        finally
        {
            File.Delete(_folder);
        }
    }

    [Fact]
    public void A_Save_Leaves_No_Temporary_File()
    {
        var storage = new Storage(_folder);
        storage.SaveSettings(new AppSettings());
        storage.SaveSettings(new AppSettings { Accent = "Red" });

        Assert.Equal([Storage.SettingsFile], Directory.GetFiles(_folder).Select(Path.GetFileName));
        Assert.Equal("Red", storage.LoadSettings().Accent);
    }
}
