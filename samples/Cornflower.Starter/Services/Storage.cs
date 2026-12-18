using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Cornflower.Starter.Models;

namespace Cornflower.Starter.Services;

/// <summary>
/// Saves the app's data as JSON files in one folder: on desktop the user's local app data, on Android the app's own
/// files. Reading never stops the app starting, and never loses what was saved:
/// <list type="bullet">
/// <item>A missing file gives the defaults.</item>
/// <item>A file that is there but can't be opened (locked, no access) gives the defaults for this run, and nothing is
/// saved over it while the app runs, as it may be fine next time.</item>
/// <item>A file that isn't JSON, or holds a value the app can't read (a theme it doesn't know, a date that isn't one, a
/// task that isn't an object), keeps everything else: only the bad value takes its default, or the bad task goes. The
/// file as it was is first copied beside itself as <c>&lt;file&gt;.&lt;UTC time&gt;.bad</c>, then what was read is
/// saved over it, so nothing in it is lost and the next start reads it cleanly. If the copy can't be made, nothing is
/// saved over the file while the app runs.</item>
/// <item>A null where a value should be (a task's title, the accent) gives that value's default.</item>
/// </list>
/// A save that fails (no room, no access) is traced and doesn't stop the app: what was changed stays for this run. A save
/// writes a temporary file of its own, flushed to the disk, and moves it over the old one, so a crash or a power cut
/// mid-save leaves the old file or the new one, never half of one; a temporary file a crash leaves goes when the file is
/// next read.
/// </summary>
public sealed class Storage(string folder)
{
    internal const string SettingsFile = "settings.json";
    internal const string TasksFile = "tasks.json";

    // The files nothing may be saved over while the app runs: one that couldn't be opened, or kept aside.
    private readonly HashSet<string> _held = new(StringComparer.Ordinal);

    /// <summary>The folder an app's data goes in: <c>Cornflower.Starter</c> in the platform's local app data.</summary>
    public static string DefaultFolder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Cornflower.Starter");

    public string Folder { get; } = folder;

    public AppSettings LoadSettings()
    {
        var (read, lost) = Load(SettingsFile, StarterJson.Default.AppSettings);
        var settings = read ?? new AppSettings();
        if (!Enum.IsDefined(settings.Theme))
            settings.Theme = new AppSettings().Theme;
        settings.Accent ??= AppSettings.DefaultAccent;
        if (lost)
            SaveSettings(settings);
        return settings;
    }

    public void SaveSettings(AppSettings settings) => Save(SettingsFile, settings, StarterJson.Default.AppSettings);

    public List<TaskItem> LoadTasks()
    {
        var (read, lost) = Load(TasksFile, StarterJson.Default.ListTaskItem);
        var tasks = (read ?? []).Where(t => t is not null).ToList();
        foreach (var task in tasks)
        {
            task.Title ??= "";
            task.Notes ??= "";
        }
        if (lost)
            SaveTasks(tasks);
        return tasks;
    }

    public void SaveTasks(List<TaskItem> tasks) => Save(TasksFile, tasks, StarterJson.Default.ListTaskItem);

    // What the file holds, null for none, and whether anything in it was lost in the reading (then it has been kept aside).
    private (T? Value, bool Lost) Load<T>(string file, JsonTypeInfo<T> type) where T : class
    {
        var path = Path.Combine(Folder, file);
        DeleteLeftovers(file);
        byte[] bytes;
        try
        {
            bytes = File.ReadAllBytes(path);
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return (null, false);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _held.Add(file);
            Trace.TraceError($"Cornflower Starter couldn't read {file}, and won't save over it this time: {e.Message}");
            return (null, false);
        }

        var (value, lost) = Read(bytes, type);
        if (lost)
            KeepAside(file, path);
        return (value, lost);
    }

    /// <summary>
    /// What <paramref name="bytes"/> hold, reading past what can't be read: each value the serializer stops on is taken
    /// out and the rest read again, so only that value takes its default (or, in a list, that item goes). Null for no
    /// JSON at all. <c>Lost</c> says whether anything was taken out or the bytes weren't JSON.
    /// </summary>
    internal static (T? Value, bool Lost) Read<T>(byte[] bytes, JsonTypeInfo<T> type) where T : class
    {
        JsonNode? node;
        try
        {
            node = JsonNode.Parse(new MemoryStream(bytes));
        }
        catch (JsonException)
        {
            return (null, true);
        }

        var lost = false;
        while (true)
        {
            try
            {
                return (node is null ? null : JsonSerializer.Deserialize(node, type), lost);
            }
            catch (JsonException e) when (node is not null && Remove(node, e.Path))
            {
                // Each pass takes a value out, so this ends.
                lost = true;
            }
            catch (JsonException)
            {
                return (null, true);
            }
        }
    }

    // Takes out the value at a serializer's path ($.Theme, $[3].Due, $[3], $['a b']), if it is there and isn't the root.
    // False if it can't: a JsonObject that holds one key twice (a hand-edited file) throws as it is first looked into,
    // and then the file is read as unreadable, never thrown from.
    private static bool Remove(JsonNode root, string? path)
    {
        try
        {
            return RemoveAt(root, path);
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException)
        {
            return false;
        }
    }

    private static bool RemoveAt(JsonNode root, string? path)
    {
        if (path is null || !path.StartsWith('$'))
            return false;

        var steps = new List<object>();
        for (var i = 1; i < path.Length;)
        {
            if (path[i] == '.')
            {
                var end = path.IndexOfAny(['.', '['], i + 1);
                end = end < 0 ? path.Length : end;
                steps.Add(path[(i + 1)..end]);
                i = end;
            }
            else if (path.AsSpan(i).StartsWith("['"))
            {
                var end = path.IndexOf("']", i + 2, StringComparison.Ordinal);
                if (end < 0)
                    return false;
                steps.Add(path[(i + 2)..end]);
                i = end + 2;
            }
            else if (path[i] == '[')
            {
                var end = path.IndexOf(']', i);
                if (end < 0 || !int.TryParse(path.AsSpan(i + 1, end - i - 1), NumberStyles.None, CultureInfo.InvariantCulture, out var index))
                    return false;
                steps.Add(index);
                i = end + 1;
            }
            else
            {
                return false;
            }
        }

        if (steps.Count == 0)
            return false;

        JsonNode? parent = root;
        foreach (var step in steps[..^1])
            parent = Child(parent, step);

        return steps[^1] switch
        {
            string name => parent is JsonObject o && o.Remove(name),
            int index when parent is JsonArray a && index < a.Count => Removed(a, index),
            _ => false,
        };

        static JsonNode? Child(JsonNode? node, object step) => step switch
        {
            string name when node is JsonObject o && o.TryGetPropertyValue(name, out var child) => child,
            int index when node is JsonArray a && index < a.Count => a[index],
            _ => null,
        };

        static bool Removed(JsonArray array, int index)
        {
            array.RemoveAt(index);
            return true;
        }
    }

    // A save cut off by a crash leaves its temporary file, which nothing reads: they go as the file is next read.
    private void DeleteLeftovers(string file)
    {
        try
        {
            foreach (var leftover in Directory.EnumerateFiles(Folder, file + ".*.tmp"))
                File.Delete(leftover);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Left for the next start: they hold nothing the app reads.
        }
    }

    // Copies a file something was lost from beside itself, so what was read can be saved over it.
    private void KeepAside(string file, string path)
    {
        var aside = $"{path}.{DateTime.UtcNow:yyyyMMdd'T'HHmmss'.'fff}.bad";
        try
        {
            File.Copy(path, aside);
            Trace.TraceWarning($"Cornflower Starter couldn't read all of {file}: it is kept as {Path.GetFileName(aside)}.");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _held.Add(file);
            Trace.TraceError($"Cornflower Starter couldn't read all of {file} or keep a copy, and won't save over it this time: {e.Message}");
        }
    }

    private void Save<T>(string file, T value, JsonTypeInfo<T> type)
    {
        if (_held.Contains(file))
        {
            Trace.TraceError($"Cornflower Starter didn't save {file}: the one there couldn't be read, and is left as it is.");
            return;
        }

        string? temporary = null;
        try
        {
            Directory.CreateDirectory(Folder);
            var path = Path.Combine(Folder, file);
            temporary = $"{path}.{Guid.NewGuid():N}.tmp";
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, value, type);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temporary, path, overwrite: true);
            temporary = null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Trace.TraceError($"Cornflower Starter couldn't save {file}: {e.Message}");
        }
        finally
        {
            if (temporary is not null)
            {
                try
                {
                    File.Delete(temporary);
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                    // Left behind: a later save uses another name, and nothing reads it.
                }
            }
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
