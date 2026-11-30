// Breaks each behaviour on its own, in a copy of the repo, and checks that a test notices. A test that can't fail proves nothing.
//
//   dotnet run tools/breakage/run.cs -- <copy> <list.json> <results.txt> <test filter> [test project]
//
// <copy> is a fresh `git clone` in a temp folder, never this repo: killing a run can leave a break in the source. A clone, not a
// robocopy, which keeps old timestamps, so that a build can skip the compile and test stale binaries. If a test needs something the
// clone lacks, it skips, so the baseline fails rather than call those breakages missed.
//
// [test project] is the copy's test project, relative to it. Left out, it's the one `*.Tests.csproj` under `tests/`, so the tool
// carries to another library unchanged (from Avonic's tools/breakage/run.js, which named its own).
//
// <list.json> is an array of breakages, each [name, file, text to find, text to put there]:
//   [["a hole goes unlisted", "tests/Cornflower.Tests/Completeness/Holes.cs", "found is ControlTheme", "found is not null"]]
//
// The unbroken copy has to pass first, having run some tests and skipped none. MISSED is a weak test or a rule that does nothing, so
// work out which. NO BUILD didn't test anything, as warnings are errors: rewrite it. NO RESULT and TIMED OUT mean the run itself failed,
// so nothing was shown, and a test that hangs takes this long to notice (10 minutes, or BREAKAGE_TIMEOUT_MS). NOT APPLIED is a break
// whose text or file isn't there. Report the true numbers. It exits 1 unless all were caught.
//
// `--self-test` checks, on real processes, what a timeout kills (see KillStrays and SelfTest below).

// The repo's Directory.Build.props sets net8.0 for the libraries, which a file-based app would take too; the SDK global.json pins
// is 10, so build for its runtime. Its other settings hold here: nullable, warnings as errors.
#:property TargetFramework=net10.0

using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

if (args is ["--self-test", ..]) return SelfTest(args[1..]);

if (args.Length < 4)
{
    Console.Error.WriteLine("Usage: dotnet run tools/breakage/run.cs -- <copy> <list.json> <results.txt> <test filter> [test project]");
    Console.Error.WriteLine("       dotnet run tools/breakage/run.cs -- --self-test");
    return 1;
}

var (clone, list, results, filter) = (Path.TrimEndingDirectorySeparator(Path.GetFullPath(args[0])), args[1], args[2], args[3]);
var project = args.Length > 4 ? args[4] : FindProject();
if (project is null) return 1;

List<(string Name, string File, string Find, string Replace)> breakages;
try
{
    breakages = ReadList(list);
}
catch (Exception error) when (error is JsonException or InvalidDataException or IOException)
{
    Console.Error.WriteLine($"{list}: {error.Message}");
    return 1;
}

var timeout = int.TryParse(Environment.GetEnvironmentVariable("BREAKAGE_TIMEOUT_MS"), out var ms) && ms > 0 ? ms : 10 * 60 * 1000;

File.WriteAllText(results, "");
var baseline = Test();
var counts = Regex.Match(baseline.Text, @"Passed:\s+(\d+),\s+Skipped:\s+(\d+)");
var ran = counts.Success ? int.Parse(counts.Groups[1].Value) : 0;
var skipped = counts.Success ? int.Parse(counts.Groups[2].Value) : 0;
if (!baseline.Built || !baseline.Passed || ran == 0 || skipped > 0)
{
    Log($"baseline RED: {ran} passed and {skipped} skipped. It has to run some, and skip none, so check the filter.");
    Log(baseline.Text[Math.Max(0, baseline.Text.Length - 3000)..]);
    return 1;
}

Log($"baseline green: {ran} tests in {project}");

var caught = 0;
foreach (var (name, file, listedFind, listedReplace) in breakages)
{
    // Only a file inside the clone: a rooted path or `..` could reach this repo, which a killed run would leave broken.
    var full = Path.GetFullPath(Path.Combine(clone, file));
    if (Path.IsPathRooted(file) || !full.StartsWith(clone + Path.DirectorySeparatorChar, StringComparison.Ordinal))
    {
        Log($"NOT APPLIED  {name}: {file} isn't a path inside the clone");
        continue;
    }
    if (!File.Exists(full))
    {
        Log($"NOT APPLIED  {name}: no {file}");
        continue;
    }

    var original = File.ReadAllBytes(full);
    var hasBom = original.AsSpan().StartsWith(Encoding.UTF8.Preamble);
    string text;
    try
    {
        text = new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(original, hasBom ? 3 : 0, original.Length - (hasBom ? 3 : 0));
    }
    catch (DecoderFallbackException)
    {
        Log($"NOT APPLIED  {name}: {file} isn't UTF-8");
        continue;
    }

    // The list's text has LF line ends; a file with CRLF ones is searched and broken in its own, so nothing else in it changes.
    var crlf = text.Contains("\r\n", StringComparison.Ordinal);
    var (find, replace) = crlf ? (ToCrlf(listedFind), ToCrlf(listedReplace)) : (listedFind, listedReplace);
    var at = text.IndexOf(find, StringComparison.Ordinal);
    if (at < 0)
    {
        Log($"NOT APPLIED  {name}");
        continue;
    }

    // The first match only, and the original's bytes put back whatever happens.
    (bool Built, bool Passed, bool TimedOut, string Text) result;
    try
    {
        File.WriteAllText(full, string.Concat(text.AsSpan(0, at), replace, text.AsSpan(at + find.Length)), new UTF8Encoding(hasBom));
        result = Test();
    }
    finally
    {
        File.WriteAllBytes(full, original);
    }

    if (result.TimedOut)
    {
        Log($"TIMED OUT    {name}");
    }
    else if (!result.Built)
    {
        var error = Regex.Match(result.Text, @"error [^\n]*").Value;
        Log($"NO BUILD     {name}: {error[..Math.Min(error.Length, 140)]}");
    }
    else if (result.Passed)
    {
        Log($"MISSED       {name}");
    }
    else
    {
        // Greedy to the last bracket, as a theory's arguments can hold their own.
        var failed = Regex.Matches(result.Text, @"\.([A-Za-z0-9_]+)(\(.*\))? \[FAIL\]").Select(match => match.Groups[1].Value).Distinct().ToList();
        if (failed.Count == 0)
        {
            Log($"NO RESULT    {name}: the run failed with no failing test");
        }
        else
        {
            caught += 1;
            Log($"caught       {name}: {string.Join(", ", failed.Take(2))}");
        }
    }
}

Log($"{caught} of {breakages.Count} caught");
return caught < breakages.Count ? 1 : 0;

static string ToCrlf(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\n", "\r\n", StringComparison.Ordinal);

string? FindProject()
{
    var tests = Path.Combine(clone, "tests");
    var found = Directory.Exists(tests)
        ? Directory.GetDirectories(tests).Order(StringComparer.Ordinal)
            .SelectMany(folder => Directory.GetFiles(folder, "*.Tests.csproj").Order(StringComparer.Ordinal)
                .Select(file => $"tests/{Path.GetFileName(folder)}/{Path.GetFileName(file)}"))
            .ToList()
        : [];
    if (found.Count == 1) return found[0];
    Console.Error.WriteLine($"Found {found.Count} *.Tests.csproj under tests/ ({string.Join(", ", found)}): name the test project.");
    return null;
}

static List<(string, string, string, string)> ReadList(string path)
{
    using var document = JsonDocument.Parse(File.ReadAllText(path), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
    if (document.RootElement.ValueKind != JsonValueKind.Array) throw new InvalidDataException("the list has to be an array of [name, file, find, replace]");
    var list = new List<(string, string, string, string)>();
    foreach (var entry in document.RootElement.EnumerateArray())
    {
        if (entry.ValueKind != JsonValueKind.Array || entry.GetArrayLength() != 4 || entry.EnumerateArray().Any(part => part.ValueKind != JsonValueKind.String))
            throw new InvalidDataException($"entry {list.Count + 1} isn't four strings, [name, file, find, replace]: {entry.GetRawText()}");
        var parts = entry.EnumerateArray().Select(part => part.GetString()!).ToArray();
        if (parts[2].Length == 0) throw new InvalidDataException($"entry {list.Count + 1} ({parts[0]}) has nothing to find");
        list.Add((parts[0], parts[1], parts[2], parts[3]));
    }
    return list;
}

(bool Built, bool Passed, bool TimedOut, string Text) Test()
{
    var build = Run("dotnet", "build", project, "--nologo", "-v", "q", "-m:8");
    if (!build.Ok) return (false, false, build.TimedOut, build.Text);
    var test = Run("dotnet", "test", project, "--nologo", "--no-build", "--filter", filter);
    return (true, test.Ok, test.TimedOut, test.Text);
}

// Arguments passed as a list, so no shell reads them. On a timeout the run's whole process tree is killed, then whatever else is
// still running from the clone (KillStrays): a test host left behind would keep the clone's binaries locked and make every later
// break NO BUILD.
(bool Ok, bool TimedOut, string Text) Run(string command, params string[] arguments)
{
    var info = new ProcessStartInfo(command) { WorkingDirectory = clone, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
    foreach (var argument in arguments) info.ArgumentList.Add(argument);
    using var process = Process.Start(info) ?? throw new InvalidOperationException($"{command} didn't start");
    var output = process.StandardOutput.ReadToEndAsync();
    var errors = process.StandardError.ReadToEndAsync();
    var timedOut = !process.WaitForExit(timeout);
    if (timedOut)
    {
        try { process.Kill(entireProcessTree: true); } catch (InvalidOperationException) { } catch (System.ComponentModel.Win32Exception) { }
        KillStrays(clone);
        process.WaitForExit(30_000);
    }
    Task.WaitAll([output, errors], TimeSpan.FromSeconds(60));
    var text = (output.IsCompletedSuccessfully ? output.Result : "") + (errors.IsCompletedSuccessfully ? errors.Result : "");
    return (!timedOut && process.HasExited && process.ExitCode == 0, timedOut, text);
}

// A stray is a process whose command line holds the clone's path, as given or as its real path, whole: `/tmp/clone`, not
// `/tmp/clone2` or `/var/tmp/clone`; or, on Windows, whose executable is in the clone. Never this process or one above it: `dotnet
// run` and this tool have the clone's path on their own command lines, and so may whatever started them (a shell, a script). The rules
// are Metered's (its #24), and `--self-test` checks them on real processes.
static void KillStrays(string clone)
{
    var table = Processes();
    if (table is null)
    {
        Console.Error.WriteLine("Strays left running: the process table couldn't be read.");
        return;
    }

    var parents = new Dictionary<int, int>();
    foreach (var row in table) parents[row.Pid] = row.Parent;
    var spared = new HashSet<int>();
    for (var pid = Environment.ProcessId; pid > 0 && spared.Add(pid);) pid = parents.GetValueOrDefault(pid);

    var windows = OperatingSystem.IsWindows();
    var comparison = windows ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
    var paths = new[] { Path.GetFullPath(clone), RealPath(clone) }.Select(Trimmed).Distinct().ToList();
    foreach (var (pid, _, executable, commandLine) in table)
    {
        if (spared.Contains(pid)) continue;
        var stray = paths.Any(path => HoldsWhole(commandLine, path, comparison)
            || (windows && executable.StartsWith(path + Path.DirectorySeparatorChar, comparison)));
        if (!stray) continue;
        try
        {
            // Each on its own, not its tree: .NET won't kill a tree holding this process, which would hide an ancestor taken for a stray.
            using var process = Process.GetProcessById(pid);
            process.Kill();
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // Gone already, or not ours to kill.
        }
    }
}

static string Trimmed(string path) => path.Length > 1 ? path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) : path;

// What can stand either side of a whole path on a command line: an argument's edge, a quote, or a separator in an option's value
// (`--x=<path>`, `-p:X=<path>;...`), a response file's `@`, or a bracket. A path inside a longer one has a name's character there
// instead.
static bool HoldsWhole(string text, string path, StringComparison comparison)
{
    for (var at = text.IndexOf(path, comparison); at >= 0; at = text.IndexOf(path, at + 1, comparison))
    {
        var before = at == 0 ? ' ' : text[at - 1];
        var end = at + path.Length;
        var after = end == text.Length ? ' ' : text[end];
        if (" \t=:;,\"'@(".Contains(before) && " \t/\\:;,\"')".Contains(after)) return true;
    }
    return false;
}

// The path with every symbolic link on the way resolved (`/tmp` is `/private/tmp` on macOS), or the full path if it can't be.
static string RealPath(string path, int depth = 0)
{
    var full = Path.GetFullPath(path);
    if (depth > 32) return full;
    try
    {
        var root = Path.GetPathRoot(full) ?? "";
        var current = root;
        foreach (var part in full[root.Length..].Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries))
        {
            var next = Path.Combine(current, part);
            var target = new FileInfo(next).LinkTarget is null ? null : new FileInfo(next).ResolveLinkTarget(true)?.FullName;
            current = target is null ? next : RealPath(target, depth + 1);
        }
        return current;
    }
    catch (IOException)
    {
        return full;
    }
}

// Every process with its parent, its executable (Windows only) and its command line; null if the table can't be read.
static List<(int Pid, int Parent, string Executable, string CommandLine)>? Processes()
{
    try
    {
        if (OperatingSystem.IsWindows())
        {
            var json = Read("powershell", "-NoProfile", "-Command",
                "[Console]::OutputEncoding = [Text.Encoding]::UTF8; Get-CimInstance Win32_Process | Select-Object ProcessId,ParentProcessId,ExecutablePath,CommandLine | ConvertTo-Json -Compress");
            using var document = JsonDocument.Parse(json);
            var rows = document.RootElement.ValueKind == JsonValueKind.Array ? document.RootElement.EnumerateArray().ToList() : [document.RootElement];
            return rows.Select(row => (
                row.GetProperty("ProcessId").GetInt32(),
                row.GetProperty("ParentProcessId").GetInt32(),
                row.GetProperty("ExecutablePath").GetString() ?? "",
                row.GetProperty("CommandLine").GetString() ?? "")).ToList();
        }

        // -ww: the whole command line, however long.
        return Read("ps", "-A", "-ww", "-o", "pid=", "-o", "ppid=", "-o", "args=")
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(line => line.Split((char[]?)null, 3, StringSplitOptions.RemoveEmptyEntries))
            .Where(parts => parts.Length >= 2 && int.TryParse(parts[0], out _) && int.TryParse(parts[1], out _))
            .Select(parts => (int.Parse(parts[0]), int.Parse(parts[1]), "", parts.Length > 2 ? parts[2] : ""))
            .ToList();
    }
    catch (Exception error) when (error is System.ComponentModel.Win32Exception or JsonException or InvalidOperationException or KeyNotFoundException)
    {
        return null;
    }
}

// `--self-test`: KillStrays on real processes, as Metered's strays.test.js tests its own; CI runs it on Linux. It makes a folder
// standing in for a clone, `clone.v1+x`, and off Windows a symbolic link to it, and starts a chain: two links with the path given (the
// link's) on their command lines, as this tool and a shell that started it have, then a runner. The runner starts strays and
// bystanders, each this tool idling with one argument, kills the strays and reports. Every link has to survive, and the runner; every
// stray has to go; every bystander has to stay.
static int SelfTest(string[] rest)
{
    switch (rest)
    {
        case ["idle", _]:
            Console.WriteLine("ready");
            Thread.Sleep(Timeout.Infinite);
            return 0;
        case ["link", var depth, var given, var real]:
            return SelfTestLink(int.Parse(depth), given, real);
        case ["runner", var given, var real]:
            return SelfTestRunner(given, real);
        case []:
            return SelfTestMain();
        default:
            Console.Error.WriteLine("Usage: dotnet run tools/breakage/run.cs -- --self-test");
            return 1;
    }
}

static Dictionary<string, string> Strays(string given, string real) => new()
{
    ["the path given"] = Path.Combine(given, "testhost.dll"),
    [OperatingSystem.IsWindows() ? "the path again" : "the real path (through the link)"] = Path.Combine(real, "testhost.dll"),
    ["the path in an option, before a `;`"] = $"-p:Root={given};x",
};

static Dictionary<string, string> Bystanders(string real) => new()
{
    ["a pattern would match it (`cloneXv11x`)"] = Path.Combine(Path.GetDirectoryName(real)!, "cloneXv11x", "testhost.dll"),
    ["its path starts with the clone's (`clone.v1+x2`)"] = Path.Combine(real + "2", "testhost.dll"),
    ["its path ends with the clone's"] = Path.Combine(Path.GetDirectoryName(real)!, "outer") + Path.Combine(real, "testhost.dll"),
};

// This tool again, with `arguments` after `--self-test`. Run by `dotnet run`, it is an apphost; by `dotnet run.dll`, the muxer.
static Process Self(params string[] arguments)
{
    var executable = Environment.ProcessPath ?? throw new InvalidOperationException("no process path");
    var info = new ProcessStartInfo(executable) { RedirectStandardOutput = true, UseShellExecute = false };
    if (Path.GetFileNameWithoutExtension(executable) == "dotnet") info.ArgumentList.Add(Environment.GetCommandLineArgs()[0]);
    info.ArgumentList.Add("--self-test");
    foreach (var argument in arguments) info.ArgumentList.Add(argument);
    return Process.Start(info) ?? throw new InvalidOperationException("the self-test didn't start");
}

static int SelfTestLink(int depth, string given, string real)
{
    using var child = depth > 0 ? Self("link", (depth - 1).ToString(), given, real) : Self("runner", given, real);
    for (var line = child.StandardOutput.ReadLine(); line is not null; line = child.StandardOutput.ReadLine()) Console.WriteLine(line);
    child.WaitForExit();
    Console.WriteLine($"survived\tlink {depth}");
    return child.ExitCode;
}

static int SelfTestRunner(string given, string real)
{
    var doomed = Strays(given, real).Select(pair => (Name: pair.Key, Process: Self("idle", pair.Value))).ToList();
    var spared = Bystanders(real).Select(pair => (Name: pair.Key, Process: Self("idle", pair.Value))).ToList();
    var all = doomed.Concat(spared).Select(entry => entry.Process).ToList();
    try
    {
        if (!Task.WaitAll(all.Select(process => process.StandardOutput.ReadLineAsync()).ToArray(), TimeSpan.FromSeconds(30)))
            throw new TimeoutException("the idle processes didn't start");
        KillStrays(given);
        var killed = doomed.Select(entry => (entry.Name, Ok: entry.Process.WaitForExit(5000))).ToList();
        // Long enough for a wrongly killed bystander to be seen to exit.
        Thread.Sleep(1000);
        var stayed = spared.Select(entry => (entry.Name, Ok: !entry.Process.HasExited)).ToList();
        Console.WriteLine("survived\trunner");
        foreach (var (name, ok) in killed) Console.WriteLine($"killed\t{ok}\t{name}");
        foreach (var (name, ok) in stayed) Console.WriteLine($"spared\t{ok}\t{name}");
        return 0;
    }
    finally
    {
        foreach (var process in all)
        {
            try { process.Kill(); } catch (InvalidOperationException) { }
            process.Dispose();
        }
    }
}

static int SelfTestMain()
{
    var root = Directory.CreateTempSubdirectory("cornflower-strays-").FullName;
    const int depth = 2;
    var lines = new List<string>();
    int? exitCode = null;
    var made = Path.Combine(root, "clone.v1+x");
    Directory.CreateDirectory(made);
    var real = RealPath(made);
    var given = made;
    if (!OperatingSystem.IsWindows())
    {
        given = Path.Combine(root, "linked");
        Directory.CreateSymbolicLink(given, made);
    }

    try
    {
        using var chain = Self("link", (depth - 1).ToString(), given, real);
        var reading = Task.Run(() =>
        {
            for (var line = chain.StandardOutput.ReadLine(); line is not null; line = chain.StandardOutput.ReadLine())
            {
                lock (lines) lines.Add(line);
            }
        });
        if (chain.WaitForExit(60_000) && reading.Wait(10_000)) exitCode = chain.ExitCode;
    }
    finally
    {
        // Whatever of the chain is still running, should a broken KillStrays have killed the runner before it stopped what it
        // started: everything with the test's folder, whose name is this run's alone, on its command line.
        var name = Path.GetFileName(root);
        foreach (var (pid, _, _, commandLine) in Processes() ?? [])
        {
            if (pid == Environment.ProcessId || !commandLine.Contains(name, StringComparison.Ordinal)) continue;
            try
            {
                using var process = Process.GetProcessById(pid);
                process.Kill();
            }
            catch (Exception error) when (error is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
            {
            }
        }
        Directory.Delete(root, true);
    }

    List<string[]> rows;
    lock (lines) rows = lines.Select(line => line.Split('\t')).ToList();
    bool Reported(string kind, string name) => rows.Any(row => row.Length == 3 && row[0] == kind && row[1] == "True" && row[2] == name);
    var checks = new List<(string Name, bool Ok)> { ("the runner survived", rows.Any(row => row is ["survived", "runner"])) };
    for (var at = 0; at < depth; at++) checks.Add(($"link {at} survived (an ancestor with the path)", rows.Any(row => row is ["survived", var who] && who == $"link {at}")));
    checks.Add(("the chain exited cleanly", exitCode == 0));
    checks.AddRange(Strays(given, real).Keys.Select(name => ($"a stray was killed: {name}", Reported("killed", name))));
    checks.AddRange(Bystanders(real).Keys.Select(name => ($"a bystander was spared: {name}", Reported("spared", name))));
    foreach (var (name, ok) in checks) Console.WriteLine($"{(ok ? "ok    " : "FAILED")}  {name}");
    var failed = checks.Count(check => !check.Ok);
    var platform = OperatingSystem.IsWindows() ? "Windows" : OperatingSystem.IsMacOS() ? "macOS" : "Linux";
    Console.WriteLine(failed == 0 ? $"{checks.Count} of {checks.Count} passed on {platform}" : $"{failed} of {checks.Count} failed on {platform}");
    return failed == 0 ? 0 : 1;
}

static string Read(string command, params string[] arguments)
{
    var info = new ProcessStartInfo(command)
    {
        RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, StandardOutputEncoding = Encoding.UTF8,
    };
    foreach (var argument in arguments) info.ArgumentList.Add(argument);
    using var process = Process.Start(info) ?? throw new InvalidOperationException($"{command} didn't start");
    var errors = process.StandardError.ReadToEndAsync();
    var output = process.StandardOutput.ReadToEnd();
    process.WaitForExit();
    if (process.ExitCode != 0) throw new InvalidOperationException($"{command} exited {process.ExitCode}: {errors.Result.Trim()}");
    return output;
}

void Log(string line)
{
    File.AppendAllText(results, line + "\n");
    Console.WriteLine(line);
}
