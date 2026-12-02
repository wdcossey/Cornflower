using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Cornflower.Starter.Models;

namespace Cornflower.Starter.Services;

/// <summary>
/// Saves the app's data as JSON files in one folder: on desktop the user's local app data, on Android the app's own
/// files. A file that is missing or can't be read gives the defaults, and a value in it that the app can't use (a null,
/// a theme it doesn't know) gives that value's default, so a bad file never stops the app starting. A save that fails
/// (no room, no access) is traced and doesn't stop the app: what was changed stays for this run.
/// </summary>
public sealed class Storage(string folder)
{
    internal const string SettingsFile = "settings.json";
    internal const string TasksFile = "tasks.json";

    /// <summary>The folder an app's data goes in: <c>Cornflower.Starter</c> in the platform's local app data.</summary>
    public static string DefaultFolder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Cornflower.Starter");

    public string Folder { get; } = folder;

    public AppSettings LoadSettings()
    {
        var settings = Load(SettingsFile, StarterJson.Default.AppSettings) ?? new AppSettings();
        if (!Enum.IsDefined(settings.Theme))
            settings.Theme = new AppSettings().Theme;
        settings.Accent ??= AppSettings.DefaultAccent;
        return settings;
    }

    public void SaveSettings(AppSettings settings) => Save(SettingsFile, settings, StarterJson.Default.AppSettings);

    public List<TaskItem> LoadTasks()
    {
        var tasks = (Load(TasksFile, StarterJson.Default.ListTaskItem) ?? []).Where(t => t is not null).ToList();
        foreach (var task in tasks)
        {
            task.Title ??= "";
            task.Notes ??= "";
        }
        return tasks;
    }

    public void SaveTasks(List<TaskItem> tasks) => Save(TasksFile, tasks, StarterJson.Default.ListTaskItem);

    private T? Load<T>(string file, JsonTypeInfo<T> type) where T : class
    {
        try
        {
            using var stream = File.OpenRead(Path.Combine(Folder, file));
            return JsonSerializer.Deserialize(stream, type);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    // Written to a temporary file and moved over the old one, so a crash mid-write never leaves half a file.
    private void Save<T>(string file, T value, JsonTypeInfo<T> type)
    {
        try
        {
            Directory.CreateDirectory(Folder);
            var path = Path.Combine(Folder, file);
            var temporary = path + ".tmp";
            using (var stream = File.Create(temporary))
                JsonSerializer.Serialize(stream, value, type);
            File.Move(temporary, path, overwrite: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Trace.TraceError($"Cornflower Starter couldn't save {file}: {e.Message}");
        }
    }
}

/// <summary>
/// The JSON for what <see cref="Storage"/> saves, made at build time: a trimmed Android build has no reflection-based
/// serializer.
/// </summary>
[JsonSourceGenerationOptions(WriteIndented = true, UseStringEnumConverter = true)]
[JsonSerializable(typeof(AppSettings))]
[JsonSerializable(typeof(List<TaskItem>))]
internal sealed partial class StarterJson : JsonSerializerContext;
