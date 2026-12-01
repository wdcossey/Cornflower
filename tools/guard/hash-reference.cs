// Writes the SHA-256 of every Microsoft file in the reference folder, one per line, for the repository guard test
// (tests/Cornflower.Tests/Repository/). Hashes and file names only: no content. It only reads the folder.
//
//   dotnet run tools/guard/hash-reference.cs -- <reference folder> tests/Cornflower.Tests/Repository/microsoft-sha256.txt
//   dotnet run tools/guard/hash-reference.cs -- --self-test
//
// It writes the list file itself, rather than to a redirected stdout, which `dotnet run`'s own messages (a first-run banner,
// a failed build) could reach; with no list file it writes to stdout. It refuses a list file inside the reference folder.
//
// Everything under the folder is Microsoft's, or decompiled or converted from Microsoft's files, except our own output,
// listed in Ours: the reference app's runs (refapp/), our screenshots (vm-extras/captures/, screens-*/, grab-test-*/), the
// inventories collect-vm.ps1 writes, the xbf tool's manifests (index.json in an xbf-json/ or sdk-json/ folder), and the
// loose notes and logs at the top. So a folder pulled later, such as another emulator image, is hashed without a change
// here. Empty files are skipped: their hash would match any empty file.
//
// A text file is hashed twice: as it is, and in the text form git stores under `* text=auto` (TextForm). The guard hashes
// a repository file both ways too, so a copy matches whichever line endings the checkout gave it.
//
// A hash found more than once keeps the name of the first file to give it, walking each folder's entries in ordinal order
// of their UTF-8 names (as Node's readdir gave them on Linux to hash-reference.js, which this replaces, #289); the lines go
// in order of the hash. `--self-test` checks the walk, the exclusions and the output on a folder it makes, and TextForm on
// tools/guard/text-form-cases.json; CI runs it.

// The repo's Directory.Build.props sets net8.0 for the libraries, which a file-based app would take too; the SDK global.json
// pins is 10, so build for its runtime. Its other settings hold here: nullable, warnings as errors.
#:property TargetFramework=net10.0

using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

if (args is ["--self-test"]) return SelfTest();

if (args.Length is < 1 or > 2 || args[0].StartsWith("--"))
{
    Console.Error.WriteLine("Usage: dotnet run tools/guard/hash-reference.cs -- <reference folder> [list file]");
    Console.Error.WriteLine("       dotnet run tools/guard/hash-reference.cs -- --self-test");
    return 1;
}

if (!Directory.Exists(args[0]))
{
    Console.Error.WriteLine($"{args[0]}: no such folder");
    return 1;
}

if (args.Length == 2 && Inside(args[1], args[0]))
{
    Console.Error.WriteLine($"{args[1]}: inside the reference folder, which this tool only reads");
    return 1;
}

var list = Encoding.UTF8.GetBytes(HashList(args[0]));
if (args.Length == 2)
{
    File.WriteAllBytes(args[1], list);
}
else
{
    using var stdout = Console.OpenStandardOutput();
    stdout.Write(list);
}
return 0;

// Whether the path is the folder or under it, links resolved, as far as they exist.
static bool Inside(string path, string folder)
{
    // Each part of the full path in turn, a link replaced by its target, worked out the same way.
    static string Real(string path)
    {
        var full = Path.GetFullPath(path);
        var real = Path.GetPathRoot(full)!;
        foreach (var part in full[real.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
        {
            var next = Path.Combine(real, part);
            FileSystemInfo info = Directory.Exists(next) ? new DirectoryInfo(next) : new FileInfo(next);
            var target = info.Exists ? info.ResolveLinkTarget(returnFinalTarget: true) : null;
            real = target is null ? next : Real(target.FullName);
        }
        return Path.TrimEndingDirectorySeparator(real);
    }

    var (file, root) = (Real(path), Real(folder));
    var comparison = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
    return file.Equals(root, comparison) || file.StartsWith(root + Path.DirectorySeparatorChar, comparison);
}

// The list's text: three lines of header, then each distinct hash and the name of the first file that gave it, by hash.
static string HashList(string root)
{
    var byHash = new Dictionary<string, string>(StringComparer.Ordinal);
    foreach (var (relative, file) in Walk(new DirectoryInfo(root), ""))
    {
        if (Ours.Any(pattern => pattern.IsMatch(relative)))
            continue;

        var bytes = File.ReadAllBytes(file.FullName);
        if (bytes.Length == 0)
            continue;

        byHash.TryAdd(Hash(bytes), file.Name);
        if (TextForm(bytes) is { } text)
            byHash.TryAdd(Hash(text), file.Name);
    }

    var lines = byHash.OrderBy(entry => entry.Key, StringComparer.Ordinal).Select(entry => $"{entry.Key}  {entry.Value}").ToList();
    return "# SHA-256 of the Microsoft files in the reference folder (pulled from the VM or an emulator image, or decompiled or\n"
        + "# converted from them), each as it is and, for text, as git stores it. Generated by tools/guard/hash-reference.cs.\n"
        + $"# {lines.Count} distinct hashes. Hashes and names only.\n"
        + string.Concat(lines.Select(line => line + "\n"));
}

// Every file under the folder, depth first, each folder's entries in ordinal order of their UTF-8 bytes, with its path from
// the root joined by '/'. A link to a folder isn't walked (it is read as a file, and fails), as the JS didn't walk one.
static IEnumerable<(string Relative, FileInfo File)> Walk(DirectoryInfo directory, string prefix)
{
    var entries = directory.EnumerateFileSystemInfos().ToList();
    entries.Sort((a, b) => Encoding.UTF8.GetBytes(a.Name).AsSpan().SequenceCompareTo(Encoding.UTF8.GetBytes(b.Name)));
    foreach (var entry in entries)
    {
        var relative = prefix + entry.Name;
        if (entry is DirectoryInfo folder && folder.LinkTarget is null)
        {
            foreach (var file in Walk(folder, relative + "/"))
                yield return file;
        }
        else
        {
            yield return (relative, new FileInfo(entry.FullName));
        }
    }
}

static string Hash(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

// The text form git stores under `* text=auto`: a UTF-8 BOM dropped and CRLF turned into LF. Null for a binary file (a NUL in
// the first 8,000 bytes, git's test) and for one with nothing left. The same code as TextForm in
// tests/Cornflower.Tests/Repository/MicrosoftFileGuard.cs, which hashes the repository's files: both are held to
// tools/guard/text-form-cases.json, here by --self-test and there by MicrosoftFileGuardTests. Change both, and the cases.
static byte[]? TextForm(byte[] bytes)
{
    if (Array.IndexOf(bytes, (byte)0, 0, Math.Min(bytes.Length, 8000)) >= 0)
        return null;

    var start = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF ? 3 : 0;
    var output = new List<byte>(bytes.Length - start);
    for (var i = start; i < bytes.Length; i++)
        if (!(bytes[i] == 0x0D && i + 1 < bytes.Length && bytes[i + 1] == 0x0A))
            output.Add(bytes[i]);

    return output.Count == 0 ? null : [.. output];
}

// `--self-test`: TextForm on the shared cases, then the whole list on a folder made in the temp folder, against the list
// hash-reference.js wrote for the same folder (a top-level note, each kind of our own output, a manifest one level too deep
// to be ours, an empty file, a BOM alone, a CRLF file under two names in folders whose ordinal and case-blind orders differ,
// and a binary file), the order of the walk itself, and that a list file inside the folder, through a link too, is refused.
static int SelfTest()
{
    var failures = 0;
    void Check(bool ok, string what)
    {
        Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {what}");
        if (!ok)
            failures++;
    }

    using (var cases = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(ToolFolder(), "text-form-cases.json"))))
    {
        foreach (var item in cases.RootElement.GetProperty("cases").EnumerateArray())
        {
            var pad = item.TryGetProperty("pad", out var p) ? p.GetInt32() : 0;
            var padding = Enumerable.Repeat((byte)'a', pad).ToArray();
            byte[] input = [.. padding, .. Convert.FromHexString(item.GetProperty("bytes").GetString()!)];
            var expected = item.GetProperty("text").GetString() is { } hex ? [.. padding, .. Convert.FromHexString(hex)] : (byte[]?)null;
            var actual = TextForm(input);
            Check(expected is null ? actual is null : actual is not null && actual.AsSpan().SequenceEqual(expected),
                $"text form: {item.GetProperty("name").GetString()}");
        }
    }

    var root = Directory.CreateTempSubdirectory("hash-reference-");
    try
    {
        byte[] crlf = "<a>\r\n</a>\r\n"u8.ToArray();
        var files = new Dictionary<string, byte[]>
        {
            ["notes.txt"] = "a note"u8.ToArray(),
            ["refapp/run/log.txt"] = "a run"u8.ToArray(),
            ["vm-extras/captures/shot.png"] = "a shot"u8.ToArray(),
            ["vm-extras/sdk/generic.xaml"] = "<Style />"u8.ToArray(),
            ["screens-1/s.png"] = "a screen"u8.ToArray(),
            ["grab-test-2/g.png"] = "a grab"u8.ToArray(),
            ["inventory-vm/inventory.json"] = "{}"u8.ToArray(),
            ["inventory-vm/inventory.md"] = "# inventory"u8.ToArray(),
            ["inventory-vm/files.json"] = "[]"u8.ToArray(),
            ["flash/xbf-json/index.json"] = "{\"xbf\": 1}"u8.ToArray(),
            ["flash/sdk-json/index.json"] = "{\"sdk\": 1}"u8.ToArray(),
            ["flash/sdk-json/one/index.json"] = "{\"sdk\": 2}"u8.ToArray(),
            ["flash/sdk-json/one/two/index.json"] = "{\"sdk\": 3}"u8.ToArray(),
            ["flash/empty.txt"] = [],
            ["flash/bom.txt"] = [0xEF, 0xBB, 0xBF],
            ["flash/B/upper.xaml"] = crlf,
            ["flash/a/lower.xaml"] = crlf,
            ["flash/binary.dll"] = [0x4D, 0x5A, 0x00, 0x0D, 0x0A],
        };
        foreach (var (path, bytes) in files)
        {
            var full = Path.Combine(root.FullName, path);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllBytes(full, bytes);
        }

        // Each folder's entries in ordinal order, whatever order the file system lists them in (created in another here).
        string[] walked =
        [
            "flash/B/upper.xaml", "flash/a/lower.xaml", "flash/binary.dll", "flash/bom.txt", "flash/empty.txt",
            "flash/sdk-json/index.json", "flash/sdk-json/one/index.json", "flash/sdk-json/one/two/index.json",
            "flash/xbf-json/index.json", "grab-test-2/g.png", "inventory-vm/files.json", "inventory-vm/inventory.json",
            "inventory-vm/inventory.md", "notes.txt", "refapp/run/log.txt", "screens-1/s.png", "vm-extras/captures/shot.png",
            "vm-extras/sdk/generic.xaml",
        ];
        Check(Walk(root, "").Select(file => file.Relative).SequenceEqual(walked), "the walk goes depth first, in ordinal order");

        var outside = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName(), "list.txt");
        Check(Inside(Path.Combine(root.FullName, "flash", "list.txt"), root.FullName)
            && Inside(Path.Combine(root.FullName, "new", "list.txt"), root.FullName)
            && Inside(root.FullName, root.FullName)
            && !Inside(outside, root.FullName)
            && !Inside(root.FullName + "-list.txt", root.FullName),
            "a list file inside the reference folder is refused, and only one inside");
        if (!OperatingSystem.IsWindows())
        {
            var link = Path.Combine(root.Parent!.FullName, root.Name + "-link");
            Directory.CreateSymbolicLink(link, root.FullName);
            try
            {
                Check(Inside(Path.Combine(link, "flash", "list.txt"), root.FullName)
                    && Inside(Path.Combine(root.FullName, "flash", "list.txt"), link),
                    "a list file inside it through a link is refused");
            }
            finally
            {
                File.Delete(link);
            }
        }

        const string expected =
            "# SHA-256 of the Microsoft files in the reference folder (pulled from the VM or an emulator image, or decompiled or\n"
            + "# converted from them), each as it is and, for text, as git stores it. Generated by tools/guard/hash-reference.cs.\n"
            + "# 7 distinct hashes. Hashes and names only.\n"
            + "17a017cb5a115f04b67393c3caa34c51a39618a1aad5e454d896406b56cf641a  index.json\n"
            + "4f53cda18c2baa0c0354bb5f9a3ecbe5ed12ab4d8e11ba873c2f11161202b945  files.json\n"
            + "6472f63ea763914828014ad7005e359f0279e2149ee4d904e5ecabfba874bf25  generic.xaml\n"
            + "9139fb06ad4d0c158785d9901163c5af650f98a8b7e2bab8e06670e26f0d8aba  upper.xaml\n"
            + "c1205764edbfa6062f826510dbb82780cd553709f6c62f09259542638ce8db74  upper.xaml\n"
            + "dceb06cddae41cd66fd6055731aa81de14495d3ce16bd1597a0c305c67d0b36e  binary.dll\n"
            + "f1945cd6c19e56b3c1c78943ef5ec18116907a4ca1efc40a57d48ab1db7adfc5  bom.txt\n";
        var actual = HashList(root.FullName);
        Check(actual == expected, "the list of a made folder is hash-reference.js's");
        if (actual != expected)
            Console.WriteLine(actual);
    }
    finally
    {
        root.Delete(recursive: true);
    }

    Console.WriteLine(failures == 0 ? "All passed." : $"{failures} failed.");
    return failures == 0 ? 0 : 1;
}

// tools/guard/: this file's folder, as `dotnet run` gives it to a file-based app, or as it was compiled.
static string ToolFolder([CallerFilePath] string source = "") =>
    AppContext.GetData("EntryPointFileDirectoryPath") as string ?? Path.GetDirectoryName(source)!;

partial class Program
{
    // Our own output under the reference folder, by path from it with '/': none of it is hashed.
    static readonly Regex[] Ours =
    [
        new(@"^[^/]+\z"),                                         // loose files at the top: notes, logs
        new(@"^refapp/"),
        new(@"^vm-extras/captures/"),
        new(@"^screens-[^/]*/"),
        new(@"^grab-test-[^/]*/"),
        new(@"^inventory-[^/]*/inventory\.(json|md)\z"),
        new(@"(^|/)(xbf-json|sdk-json(/[^/]+)?)/index\.json\z"),
    ];
}
