// Checks the packages `dotnet pack Cornflower.sln` writes, for CI (.github/workflows/ci.yml) and before a release
// (docs/RELEASING.md). It reads the folder only.
//
//   dotnet pack Cornflower.sln --configuration Release --output artifacts/packages
//   dotnet run tools/pack/check-packages.cs -- artifacts/packages Directory.Build.props [--repository <owner>/<name>] [--tag <tag>]
//   dotnet run tools/pack/check-packages.cs -- --version Directory.Build.props
//   dotnet run tools/pack/check-packages.cs -- --self-test
//
// It fails unless the folder holds exactly the five libraries' packages and their symbols packages, nothing else (no tool,
// sample or test), and each package:
// - has the version Directory.Build.props gives (VersionPrefix, then VersionSuffix after a dash if there is one);
// - has its licence expression, and the licence files it carries beside Apache-2.0's;
// - has a README, named in its nuspec and in the package;
// - names the repository and the commit it was built from;
// - depends on exactly the Cornflower packages it should, each at exactly its own version ("[0.0.1-alpha]", not
//   ">= 0.0.1-alpha"), as a theme uses Cornflower.Controls' internals (CLAUDE.md, rule 7; Directory.Build.targets);
// - has its assembly for each of the libraries' frameworks (CornflowerLibraryFrameworks in Directory.Build.props) and
//   for no other, and beside each assembly its XML documentation file, the assembly's own, for IntelliSense (#363), a dependency group for each and no other, and its symbols package each assembly's portable pdb (and no
//   other framework's) with SourceLink to
//   the repository on GitHub, at the commit its nuspec names. SourceLink maps to the clone's origin, so in a fork's clone or CI, give the fork's
//   --repository (CI passes its own); the nuspec's repository is this one's, set in Directory.Build.props, in any clone.
// - has release notes only in a release's pack (.github/workflows/release.yml): given --tag, the tag must be v and the
//   version, and each package's release notes the link to that tag's GitHub Release; without it, a package has none.
// Other dependencies (Avalonia and the rest) aren't checked: they stay ">=", as the SDK writes them.
//
// `--version` prints the version Directory.Build.props gives, as the packages are named, for the release workflow's tag
// check.
//
// `--self-test` builds a good folder of fake packages, checks that it passes, then breaks it one way at a time and checks
// that each fails; CI runs it.

// The repo's Directory.Build.props gives a project outside src/ net10.0; say so here too, so the tool runs on that runtime
// whatever the props say. Their other settings hold here: nullable, warnings as errors.
#:property TargetFramework=net10.0

using System.Collections.Immutable;
using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

if (args is ["--self-test"]) return SelfTest();

if (args is ["--version", var versionProps])
{
    try
    {
        Console.WriteLine(VersionOf(versionProps));
        return 0;
    }
    catch (Exception e) when (e is IOException or InvalidDataException or System.Xml.XmlException or FormatException or OverflowException)
    {
        Console.Error.WriteLine($"{versionProps}: {e.Message}");
        return 1;
    }
}

var sourceRepository = DefaultRepository;
string? tag = null;
var positional = new List<string>();
for (var i = 0; i < args.Length; i++)
{
    if (args[i] == "--repository" && i + 1 < args.Length && Regex.IsMatch(args[i + 1], "^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$"))
        sourceRepository = args[++i];
    else if (args[i] == "--tag" && i + 1 < args.Length && !args[i + 1].StartsWith("--"))
        tag = args[++i];
    else
        positional.Add(args[i]);
}
args = [.. positional];

if (args.Length != 2 || args.Any(a => a.StartsWith("--")))
{
    Console.Error.WriteLine("Usage: dotnet run tools/pack/check-packages.cs -- <packages folder> <Directory.Build.props> [--repository <owner>/<name>] [--tag <tag>]");
    Console.Error.WriteLine("       dotnet run tools/pack/check-packages.cs -- --version <Directory.Build.props>");
    Console.Error.WriteLine("       dotnet run tools/pack/check-packages.cs -- --self-test");
    return 1;
}

if (!Directory.Exists(args[0]))
{
    Console.Error.WriteLine($"{args[0]}: no such folder");
    return 1;
}

string version;
string[] frameworks;
try
{
    version = VersionOf(args[1]);
    frameworks = FrameworksOf(args[1]);
}
catch (Exception e) when (e is IOException or InvalidDataException or System.Xml.XmlException or FormatException or OverflowException)
{
    Console.Error.WriteLine($"{args[1]}: {e.Message}");
    return 1;
}

var problems = Check(args[0], version, frameworks, sourceRepository, tag);
foreach (var problem in problems)
    Console.Error.WriteLine(problem);
Console.WriteLine(problems.Count == 0
    ? $"The five packages and their symbols packages at {version}: all as they should be."
    : $"{problems.Count} problems.");
return problems.Count == 0 ? 0 : 1;

// The version a plain `dotnet pack` gives: VersionPrefix, then -VersionSuffix if there is one, as NuGet normalises it. Each
// is read as a literal: one set under a condition, or from another property, is refused rather than guessed at.
static string VersionOf(string props)
{
    var root = XDocument.Load(props).Root ?? throw new InvalidDataException("empty");
    var prefix = LiteralProperty(root, "VersionPrefix");
    if (string.IsNullOrEmpty(prefix))
        throw new InvalidDataException("no VersionPrefix");
    var suffix = LiteralProperty(root, "VersionSuffix");
    return Normalise(string.IsNullOrEmpty(suffix) ? prefix : $"{prefix}-{suffix}");
}

// The frameworks every library builds for, CornflowerLibraryFrameworks, read as a literal as the version is.
static string[] FrameworksOf(string props)
{
    var root = XDocument.Load(props).Root ?? throw new InvalidDataException("empty");
    var frameworks = (LiteralProperty(root, "CornflowerLibraryFrameworks") ?? "")
        .Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
    return frameworks.Length > 0 ? frameworks : throw new InvalidDataException("no CornflowerLibraryFrameworks");
}

// A property set once, unconditionally, as a literal, or null if it isn't set: one set under a condition, or from another
// property, is refused rather than guessed at.
static string? LiteralProperty(XElement root, string name)
{
    var elements = root.Descendants().Where(e => e.Name.LocalName == name).ToList();
    if (elements.Count > 1 || elements.Any(e => e.Attribute("Condition") is not null || e.Parent?.Attribute("Condition") is not null))
        throw new InvalidDataException($"{name} is set more than once or under a condition: set it once, plainly");
    var value = elements.SingleOrDefault()?.Value.Trim();
    if (value?.Contains("$(") == true)
        throw new InvalidDataException($"{name} is made from another property: set it as a literal");
    return value;
}

// A version as NuGet writes it in a package's name: three numbers at least, a fourth only if it isn't 0, no leading zeros,
// no build metadata (after a '+').
static string Normalise(string version)
{
    if (version.IndexOf('+') is var plus and >= 0)
        version = version[..plus];
    var dash = version.IndexOf('-');
    var (numbers, label) = dash >= 0 ? (version[..dash], version[dash..]) : (version, "");
    var parts = numbers.Split('.').Select(part => int.Parse(part, System.Globalization.CultureInfo.InvariantCulture).ToString(System.Globalization.CultureInfo.InvariantCulture)).ToList();
    if (parts.Count is < 1 or > 4)
        throw new FormatException($"{version}: not a version");
    while (parts.Count < 3)
        parts.Add("0");
    if (parts.Count == 4 && parts[3] == "0")
        parts.RemoveAt(3);
    return string.Join('.', parts) + label;
}

// Every problem with the folder's packages, or none. Each package is expected to hold the frameworks given and no others.
// SourceLink is expected to map to the repository given (owner/name). Given the release's tag, it must be v and the
// version, and each package's release notes link to that tag's release.
static List<string> Check(string folder, string version, string[] frameworks, string sourceRepository, string? tag = null)
{
    var problems = new List<string>();

    if (tag is not null && tag != $"v{version}")
        problems.Add($"the tag {tag} isn't v{version}, the version Directory.Build.props gives");
    var releaseNotes = tag is null ? null : ReleaseUrl(tag);

    var expected = Packages.SelectMany(p => new[] { $"{p.Id}.{version}.nupkg", $"{p.Id}.{version}.snupkg" }).ToHashSet();
    var found = Directory.EnumerateFiles(folder)
        .Select(Path.GetFileName)
        .Where(name => name!.EndsWith(".nupkg", StringComparison.OrdinalIgnoreCase)
            || name.EndsWith(".snupkg", StringComparison.OrdinalIgnoreCase))
        .Select(name => name!)
        .ToHashSet();

    foreach (var name in found.Except(expected).Order(StringComparer.Ordinal))
        problems.Add($"{name}: not one of the five libraries' packages at {version}");
    foreach (var name in expected.Except(found).Order(StringComparer.Ordinal))
        problems.Add($"{name}: missing");

    foreach (var package in Packages)
    {
        var nupkg = Path.Combine(folder, $"{package.Id}.{version}.nupkg");
        string? commit = null;
        if (File.Exists(nupkg))
            Read(nupkg, () =>
            {
                commit = CommitOf(nupkg);
                return CheckPackage(nupkg, package, version, frameworks, releaseNotes);
            });

        var snupkg = Path.Combine(folder, $"{package.Id}.{version}.snupkg");
        if (File.Exists(snupkg))
            Read(snupkg, () => CheckSymbols(snupkg, package, frameworks, sourceRepository, commit));
    }

    // A package that can't be read (a truncated zip, a nuspec that isn't XML) is a problem too, and the rest are checked.
    void Read(string path, Func<IEnumerable<string>> check)
    {
        try
        {
            problems.AddRange(check().Select(p => $"{Path.GetFileName(path)}: {p}").ToList());
        }
        catch (Exception e) when (e is InvalidDataException or IOException or System.Xml.XmlException)
        {
            problems.Add($"{Path.GetFileName(path)}: unreadable ({e.Message})");
        }
    }

    return problems;
}

static IEnumerable<string> CheckPackage(string path, Package package, string version, string[] frameworks, string? releaseNotes)
{
    using var zip = ZipFile.OpenRead(path);
    var nuspec = Nuspec(zip);
    if (nuspec is null)
    {
        yield return "no nuspec";
        yield break;
    }

    var metadata = nuspec.Root!.Elements().FirstOrDefault(e => e.Name.LocalName == "metadata");
    string? Metadata(string name) => metadata?.Elements().FirstOrDefault(e => e.Name.LocalName == name)?.Value.Trim();
    XElement? MetadataElement(string name) => metadata?.Elements().FirstOrDefault(e => e.Name.LocalName == name);

    if (Metadata("id") != package.Id)
        yield return $"id is {Metadata("id")}, not {package.Id}";
    if (Metadata("version") is not { } packed || Normalise(packed) != version)
        yield return $"version is {Metadata("version")}, not {version}";

    var licence = MetadataElement("license");
    if (licence?.Attribute("type")?.Value != "expression" || licence.Value.Trim() != package.Licence)
        yield return $"licence is {licence?.Attribute("type")?.Value} '{licence?.Value.Trim()}', not the expression '{package.Licence}'";
    foreach (var file in package.LicenceFiles)
        if (Entry(zip, file) is not { Length: > 0 })
            yield return $"no {file}";

    var readme = Metadata("readme");
    if (string.IsNullOrEmpty(readme))
        yield return "no readme in the nuspec";
    else if (Entry(zip, readme) is not { Length: > 0 })
        yield return $"no {readme} in the package";

    if (string.IsNullOrEmpty(Metadata("description")))
        yield return "no description";

    // Set at pack time by the release workflow alone, so a package from CI or a local pack has none.
    if (Metadata("releaseNotes") is var notes && notes != releaseNotes)
        yield return releaseNotes is null
            ? $"has release notes '{notes}', which only a release's pack sets (--tag)"
            : $"release notes are '{notes}', not {releaseNotes}";

    var repository = MetadataElement("repository");
    if (repository?.Attribute("url")?.Value != RepositoryUrl)
        yield return $"repository is '{repository?.Attribute("url")?.Value}', not {RepositoryUrl}";
    if (repository?.Attribute("commit")?.Value is not { } commit || !Regex.IsMatch(commit, "^[0-9a-f]{40}$"))
        yield return "no commit in the repository element";

    foreach (var framework in frameworks)
    {
        if (Entry(zip, $"lib/{framework}/{package.Id}.dll") is not { Length: > 0 })
            yield return $"no lib/{framework}/{package.Id}.dll";
        if (DocumentationProblem(zip, $"lib/{framework}/{package.Id}.xml", package.Id) is { } problem)
            yield return problem;
    }
    foreach (var other in LibFolders(zip).Except(frameworks).Order(StringComparer.Ordinal))
        yield return $"has lib/{other}/, not one of the libraries' frameworks ({string.Join(", ", frameworks)})";

    // Each target framework's group lists the dependencies again: one group for each framework, and each checked.
    var groups = MetadataElement("dependencies")?.Elements().Where(e => e.Name.LocalName == "group").ToList() ?? [];
    var grouped = groups.Select(g => g.Attribute("targetFramework")?.Value ?? "").ToHashSet();
    foreach (var framework in frameworks.Where(f => !grouped.Contains(f)))
        yield return $"no dependency group for {framework}";
    foreach (var other in grouped.Except(frameworks).Order(StringComparer.Ordinal))
        yield return $"has a dependency group for {(other == "" ? "no framework" : other)}, not one of the libraries' frameworks";
    foreach (var group in groups)
    {
        var framework = group.Attribute("targetFramework")?.Value ?? "(no framework)";
        var ours = group.Elements()
            .Where(e => e.Name.LocalName == "dependency")
            .Select(e => (Id: e.Attribute("id")?.Value ?? "", Range: e.Attribute("version")?.Value ?? ""))
            .Where(d => d.Id == "Cornflower" || d.Id.StartsWith("Cornflower.", StringComparison.Ordinal))
            .ToList();

        foreach (var (id, range) in ours)
            if (range != $"[{version}]")
                yield return $"{framework}: depends on {id} '{range}', not exactly '[{version}]'";

        var ids = ours.Select(d => d.Id).ToHashSet();
        foreach (var id in package.Needs.Where(id => !ids.Contains(id)))
            yield return $"{framework}: doesn't depend on {id}";
        foreach (var id in ids.Where(id => !package.Needs.Contains(id)))
            yield return $"{framework}: depends on {id}, which it shouldn't";
    }
}

// What is wrong with an assembly's XML documentation file, or null: it must be there, and be the compiler's file for that
// assembly (a <doc> whose <assembly><name> is the package's id), so IntelliSense finds it beside the dll.
static string? DocumentationProblem(ZipArchive zip, string path, string assembly)
{
    if (Entry(zip, path) is not { Length: > 0 } bytes)
        return $"no {path}";
    try
    {
        var root = XDocument.Load(new MemoryStream(bytes)).Root;
        var name = root?.Element("assembly")?.Element("name")?.Value.Trim();
        return root?.Name.LocalName == "doc" && name == assembly ? null : $"{path} isn't {assembly}'s documentation file";
    }
    catch (System.Xml.XmlException e)
    {
        return $"{path} isn't XML ({e.Message})";
    }
}

// The GitHub Release a tag's packages link to in their release notes: this repository's, as the nuspec's repository is.
static string ReleaseUrl(string tag) => $"{RepositoryUrl}/releases/tag/{tag}";

// The commit a package's nuspec names, or null.
static string? CommitOf(string nupkg)
{
    using var zip = ZipFile.OpenRead(nupkg);
    return Nuspec(zip)?.Descendants().FirstOrDefault(e => e.Name.LocalName == "repository")?.Attribute("commit")?.Value;
}

// The symbols package holds the assembly's portable pdb, whose SourceLink maps the sources to the repository on GitHub, at
// the commit the package's nuspec names, when it names one.
static IEnumerable<string> CheckSymbols(string path, Package package, string[] frameworks, string sourceRepository, string? commit)
{
    var root = $"https://raw.githubusercontent.com/{sourceRepository}/{commit}{(commit is null ? "" : "/")}";
    using var zip = ZipFile.OpenRead(path);
    foreach (var framework in frameworks)
        foreach (var problem in CheckPdb(zip, $"lib/{framework}/{package.Id}.pdb", root))
            yield return problem;
    foreach (var other in LibFolders(zip).Except(frameworks).Order(StringComparer.Ordinal))
        yield return $"has lib/{other}/, not one of the libraries' frameworks";
}

static IEnumerable<string> CheckPdb(ZipArchive zip, string pdbPath, string root)
{
    if (Entry(zip, pdbPath) is not { } pdb)
    {
        yield return $"no {pdbPath}";
        yield break;
    }

    string? sourceLink;
    try
    {
        using var provider = MetadataReaderProvider.FromPortablePdbStream(new MemoryStream(pdb));
        var reader = provider.GetMetadataReader();
        sourceLink = reader.GetCustomDebugInformation(EntityHandle.ModuleDefinition)
            .Select(reader.GetCustomDebugInformation)
            .Where(info => reader.GetGuid(info.Kind) == SourceLinkKind)
            .Select(info => Encoding.UTF8.GetString(reader.GetBlobBytes(info.Value)))
            .FirstOrDefault();
    }
    catch (BadImageFormatException e)
    {
        sourceLink = null;
        pdbPath += $" ({e.Message})";
    }

    if (sourceLink is null)
        yield return $"{pdbPath} isn't a portable pdb with SourceLink";
    else if (!sourceLink.Contains(root, StringComparison.Ordinal))
        yield return $"{pdbPath}'s SourceLink doesn't map to {root}: {sourceLink}";
}

static XDocument? Nuspec(ZipArchive zip)
{
    var entry = zip.Entries.FirstOrDefault(e => !e.FullName.Contains('/') && e.FullName.EndsWith(".nuspec", StringComparison.Ordinal));
    if (entry is null)
        return null;
    using var stream = entry.Open();
    return XDocument.Load(stream);
}

// The framework folders under lib/ that hold anything.
static IEnumerable<string> LibFolders(ZipArchive zip) => zip.Entries
    .Select(e => e.FullName.Split('/'))
    .Where(parts => parts.Length > 2 && parts[0] == "lib")
    .Select(parts => parts[1])
    .Distinct();

// An entry's bytes, by its path in the package (NuGet writes '/'), or null.
static byte[]? Entry(ZipArchive zip, string path)
{
    var entry = zip.GetEntry(path.TrimStart('/'));
    if (entry is null)
        return null;
    using var stream = entry.Open();
    using var bytes = new MemoryStream();
    stream.CopyTo(bytes);
    return bytes.ToArray();
}

static int SelfTest()
{
    var failures = 0;
    void Expect(bool ok, string what)
    {
        Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {what}");
        if (!ok) failures++;
    }

    const string Version = "0.0.1-alpha";
    string[] Frameworks = ["net8.0", "net9.0", "net10.0", "net11.0"];
    var root = Directory.CreateTempSubdirectory("check-packages-");
    try
    {
        // The version from a props file like the repo's, with and without a suffix.
        var props = Path.Combine(root.FullName, "Directory.Build.props");
        File.WriteAllText(props, "<Project><PropertyGroup><VersionPrefix>0.0.1</VersionPrefix><VersionSuffix>alpha</VersionSuffix></PropertyGroup></Project>");
        Expect(VersionOf(props) == Version, "the version is VersionPrefix-VersionSuffix");
        File.WriteAllText(props, "<Project><PropertyGroup><VersionPrefix>1.0.0</VersionPrefix></PropertyGroup></Project>");
        Expect(VersionOf(props) == "1.0.0", "with no VersionSuffix, the version is VersionPrefix");
        Expect(Normalise("0.1") == "0.1.0" && Normalise("1.0.0.0") == "1.0.0" && Normalise("1.0.0.1") == "1.0.0.1"
            && Normalise("01.2.3-alpha.2+ci") == "1.2.3-alpha.2", "the version is normalised as NuGet names a package");
        File.WriteAllText(props, "<Project><PropertyGroup><VersionPrefix>1.0.0</VersionPrefix><VersionSuffix Condition=\"'$(X)' == ''\">alpha</VersionSuffix></PropertyGroup></Project>");
        Expect(Throws(() => VersionOf(props)), "a VersionSuffix under a condition is refused");
        File.WriteAllText(props, "<Project><PropertyGroup><VersionPrefix>$(Major).0.0</VersionPrefix></PropertyGroup></Project>");
        Expect(Throws(() => VersionOf(props)), "a VersionPrefix made from another property is refused");

        // The frameworks, from the same file.
        File.WriteAllText(props, "<Project><PropertyGroup><CornflowerLibraryFrameworks>net8.0;net9.0;net10.0;net11.0</CornflowerLibraryFrameworks><TargetFrameworks Condition=\"'$(X)' == 'true'\">$(CornflowerLibraryFrameworks)</TargetFrameworks></PropertyGroup></Project>");
        Expect(FrameworksOf(props).SequenceEqual(Frameworks), "the frameworks are CornflowerLibraryFrameworks, in order");
        File.WriteAllText(props, "<Project><PropertyGroup Condition=\"'$(X)' == ''\"><CornflowerLibraryFrameworks>net10.0</CornflowerLibraryFrameworks></PropertyGroup></Project>");
        Expect(Throws(() => FrameworksOf(props)), "CornflowerLibraryFrameworks under a condition is refused");
        File.WriteAllText(props, "<Project><PropertyGroup><VersionPrefix>1.0.0</VersionPrefix></PropertyGroup></Project>");
        Expect(Throws(() => FrameworksOf(props)), "no CornflowerLibraryFrameworks is refused");

        // A folder made fresh for each case, good but for what the case breaks.
        var n = 0;
        List<string> Run(Action<string>? breakIt = null, Func<Package, Fake, Fake>? fake = null, string version = Version,
            string repository = DefaultRepository, string? tag = null)
        {
            var folder = Path.Combine(root.FullName, $"case{n++}");
            Directory.CreateDirectory(folder);
            foreach (var package in Packages)
                WriteFake(folder, package, fake?.Invoke(package, Fake.Good(package)) ?? Fake.Good(package), Version, Frameworks);
            breakIt?.Invoke(folder);
            return Check(folder, version, Frameworks, repository, tag);
        }

        var good = Run();
        Expect(good.Count == 0, "the five good packages pass" + string.Concat(good.Select(p => "\n       " + p)));

        static bool Throws(Action action)
        {
            try { action(); return false; }
            catch (Exception e) when (e is InvalidDataException or FormatException) { return true; }
        }

        bool Fails(List<string> problems, string contains) => problems.Count > 0 && problems.All(p => p.Contains(contains, StringComparison.Ordinal));

        Expect(Fails(Run(version: "0.0.2-alpha"), "0.0.2-alpha"), "another version fails");
        Expect(Fails(Run(f => File.Delete(Path.Combine(f, $"Cornflower.Themes.Wp81.{Version}.nupkg"))), "missing"),
            "a missing package fails");
        Expect(Fails(Run(f => File.Delete(Path.Combine(f, $"Cornflower.Controls.{Version}.snupkg"))), "missing"),
            "a missing symbols package fails");
        Expect(Fails(Run(f => File.Copy(Path.Combine(f, $"Cornflower.{Version}.nupkg"), Path.Combine(f, $"lucide.{Version}.nupkg"))),
            "not one of"), "a tool's package fails");
        Expect(Fails(Run(fake: (p, f) => p.Id == "Cornflower.Themes.Wp81" ? f with { Range = Version } : f), "not exactly"),
            "a Cornflower dependency on >= its version fails");
        Expect(Fails(Run(fake: (p, f) => p.Id == "Cornflower" ? f with { Needs = ["Cornflower.Controls"] } : f), "doesn't depend on"),
            "a missing Cornflower dependency fails");
        Expect(Fails(Run(fake: (p, f) => p.Id == "Cornflower.Controls" ? f with { Needs = ["Cornflower.Themes.Wp81"] } : f),
            "which it shouldn't"), "an extra Cornflower dependency fails");
        Expect(Run(fake: (p, f) => p.Id == "Cornflower.Controls" ? f with { Others = [("Avalonia", "12.1.4")] } : f).Count == 0,
            "another dependency at >= its version passes");
        Expect(Fails(Run(fake: (p, f) => p.Id == "Cornflower.Themes.Wp81" ? f with { Licence = "Apache-2.0" } : f), "licence"),
            "the wrong licence expression fails");
        Expect(Fails(Run(fake: (p, f) => p.Id == "Cornflower.Controls" ? f with { Files = [] } : f), "icons/Lucide/LICENSE"),
            "a missing licence file fails");
        Expect(Fails(Run(fake: (p, f) => p.Id == "Cornflower" ? f with { Readme = false } : f), "readme"),
            "a missing README fails");
        Expect(Fails(Run(fake: (p, f) => p.Id == "Cornflower" ? f with { Commit = false } : f), "commit"),
            "a missing commit fails");
        Expect(Fails(Run(fake: (p, f) => p.Id == "Cornflower" ? f with { SourceLink = null } : f), "SourceLink"),
            "a pdb without SourceLink fails");
        Expect(Fails(Run(fake: (p, f) => p.Id == "Cornflower" ? f with { SourceLink = """{"documents":{"/_/*":"https://example.org/*"}}""" } : f),
            "doesn't map"), "SourceLink elsewhere fails");
        var otherCommit = $$$"""{"documents":{"/_/*":"https://raw.githubusercontent.com/wdcossey/Cornflower/{{{new string('b', 40)}}}/*"}}""";
        Expect(Fails(Run(fake: (p, f) => p.Id == "Cornflower" ? f with { SourceLink = otherCommit } : f), "doesn't map"),
            "SourceLink at another commit than the nuspec's fails");
        var fork = $$$"""{"documents":{"/_/*":"https://raw.githubusercontent.com/someone/Cornflower/{{{new string('a', 40)}}}/*"}}""";
        Expect(Run(fake: (p, f) => f with { SourceLink = fork }, repository: "someone/Cornflower").Count == 0,
            "a fork's SourceLink passes with the fork's --repository");
        Expect(Fails(Run(fake: (p, f) => f with { SourceLink = fork }), "doesn't map"),
            "a fork's SourceLink fails without it");
        Expect(Fails(Run(fake: (p, f) => p.Id == "Cornflower.Controls" ? f with { NoLib = "net9.0" } : f), "no lib/net9.0/"),
            "a framework's missing assembly fails");
        Expect(Fails(Run(fake: (p, f) => p.Id == "Cornflower.Controls" ? f with { NoDocs = "net10.0" } : f), "no lib/net10.0/Cornflower.Controls.xml"),
            "a framework's missing documentation file fails");
        Expect(Fails(Run(fake: (p, f) => p.Id == "Cornflower.Themes.Wp81" ? f with { DocsFor = "Cornflower.Controls" } : f),
            "isn't Cornflower.Themes.Wp81's documentation file"), "another assembly's documentation file fails");
        Expect(Fails(Run(fake: (p, f) => p.Id == "Cornflower" ? f with { DocsFor = "<" } : f), "isn't XML"),
            "a documentation file that isn't XML fails");
        Expect(Fails(Run(fake: (p, f) => p.Id == "Cornflower.Controls" ? f with { ExtraLib = "net7.0" } : f), "has lib/net7.0/"),
            "an assembly for another framework fails");
        Expect(Fails(Run(fake: (p, f) => p.Id == "Cornflower.Themes.Wp81" ? f with { NoGroup = "net11.0" } : f), "no dependency group for net11.0"),
            "a framework's missing dependency group fails");
        Expect(Fails(Run(fake: (p, f) => p.Id == "Cornflower" ? f with { NoPdb = "net8.0" } : f), "no lib/net8.0/Cornflower.pdb"),
            "a framework's missing pdb fails");
        Expect(Fails(Run(fake: (p, f) => p.Id == "Cornflower.Themes.Wp81" ? f with { ExtraGroup = "net7.0" } : f),
            "has a dependency group for net7.0"), "a dependency group for another framework fails");
        Expect(Fails(Run(fake: (p, f) => p.Id == "Cornflower" ? f with { ExtraPdb = "net7.0" } : f), "has lib/net7.0/"),
            "a pdb for another framework fails");
        Expect(Fails(Run(f => File.WriteAllBytes(Path.Combine(f, $"Cornflower.Themes.Wp81.{Version}.nupkg"), "PK"u8.ToArray())),
            "unreadable"), "a truncated package is reported, not thrown");

        // A release's pack: the tag is v and the version, and every package links to its release.
        Fake Notes(Fake f, string tag) => f with { ReleaseNotes = ReleaseUrl(tag) };
        Expect(ReleaseUrl("v0.0.1-alpha") == "https://github.com/wdcossey/Cornflower/releases/tag/v0.0.1-alpha",
            "a release's notes link to its GitHub Release");
        var released = Run(fake: (p, f) => Notes(f, $"v{Version}"), tag: $"v{Version}");
        Expect(released.Count == 0, "a release's packages pass with its tag" + string.Concat(released.Select(p => "\n       " + p)));
        Expect(Fails(Run(fake: (p, f) => Notes(f, "v0.0.2-alpha"), tag: "v0.0.2-alpha"), "the tag v0.0.2-alpha isn't"),
            "a tag of another version fails");
        Expect(Fails(Run(fake: (p, f) => Notes(f, "v0.0.1.0-alpha"), tag: "v0.0.1.0-alpha"), "the tag v0.0.1.0-alpha isn't"),
            "a tag that isn't the version as the packages are named fails");
        Expect(Fails(Run(fake: (p, f) => Notes(f, Version), tag: Version), $"the tag {Version} isn't"),
            "a tag without its v fails");
        Expect(Fails(Run(tag: $"v{Version}"), "release notes are ''"), "a release's packages without release notes fail");
        Expect(Fails(Run(fake: (p, f) => p.Id == "Cornflower" ? Notes(f, "v0.0.1-alpha.2") : Notes(f, $"v{Version}"), tag: $"v{Version}"),
            "v0.0.1-alpha.2"), "a package linking to another release fails");
        Expect(Fails(Run(fake: (p, f) => p.Id == "Cornflower" ? Notes(f, $"v{Version}") : f), "only a release's pack"),
            "release notes without a tag fail");
    }
    finally
    {
        root.Delete(recursive: true);
    }

    Console.WriteLine(failures == 0 ? "All passed." : $"{failures} failed.");
    return failures == 0 ? 0 : 1;
}

// A fake package and its symbols package, as the SDK writes them, from what Fake says.
static void WriteFake(string folder, Package package, Fake fake, string version, string[] frameworks)
{
    XNamespace ns = "http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd";
    var dependencies = fake.Needs.Select(id => (Id: id, Range: fake.Range ?? $"[{version}]")).Concat(fake.Others)
        .Select(d => new XElement(ns + "dependency", new XAttribute("id", d.Id), new XAttribute("version", d.Range)));
    var nuspec = new XDocument(new XElement(ns + "package",
        new XElement(ns + "metadata",
            new XElement(ns + "id", package.Id),
            new XElement(ns + "version", version),
            new XElement(ns + "license", new XAttribute("type", "expression"), fake.Licence),
            fake.Readme ? new XElement(ns + "readme", "README.md") : null,
            new XElement(ns + "description", "A package."),
            fake.ReleaseNotes is null ? null : new XElement(ns + "releaseNotes", fake.ReleaseNotes),
            new XElement(ns + "repository", new XAttribute("type", "git"), new XAttribute("url", RepositoryUrl),
                fake.Commit ? new XAttribute("commit", new string('a', 40)) : null),
            new XElement(ns + "dependencies",
                frameworks.Where(f => f != fake.NoGroup).Append(fake.ExtraGroup).OfType<string>()
                    .Select(f => new XElement(ns + "group", new XAttribute("targetFramework", f), dependencies))))));

    using (var zip = ZipFile.Open(Path.Combine(folder, $"{package.Id}.{version}.nupkg"), ZipArchiveMode.Create))
    {
        Add(zip, $"{package.Id}.nuspec", Encoding.UTF8.GetBytes(nuspec.ToString()));
        foreach (var framework in frameworks.Where(f => f != fake.NoLib).Append(fake.ExtraLib).OfType<string>())
            Add(zip, $"lib/{framework}/{package.Id}.dll", [0x4d, 0x5a]);
        foreach (var framework in frameworks.Where(f => f != fake.NoLib && f != fake.NoDocs))
            Add(zip, $"lib/{framework}/{package.Id}.xml", Encoding.UTF8.GetBytes(fake.DocsFor == "<"
                ? "<doc><assembly>"
                : $"<?xml version=\"1.0\"?><doc><assembly><name>{fake.DocsFor ?? package.Id}</name></assembly><members /></doc>"));
        if (fake.Readme)
            Add(zip, "README.md", "# A package\n"u8.ToArray());
        foreach (var file in fake.Files)
            Add(zip, file, "Licence text.\n"u8.ToArray());
    }

    using (var zip = ZipFile.Open(Path.Combine(folder, $"{package.Id}.{version}.snupkg"), ZipArchiveMode.Create))
    {
        Add(zip, $"{package.Id}.nuspec", Encoding.UTF8.GetBytes(nuspec.ToString()));
        foreach (var framework in frameworks.Where(f => f != fake.NoPdb).Append(fake.ExtraPdb).OfType<string>())
            Add(zip, $"lib/{framework}/{package.Id}.pdb", Pdb(fake.SourceLink));
    }

    static void Add(ZipArchive zip, string path, byte[] bytes)
    {
        using var stream = zip.CreateEntry(path).Open();
        stream.Write(bytes);
    }
}

// A portable pdb with nothing in it but, if given, SourceLink's JSON on the module.
static byte[] Pdb(string? sourceLink)
{
    var metadata = new MetadataBuilder();
    if (sourceLink is not null)
        metadata.AddCustomDebugInformation(EntityHandle.ModuleDefinition, metadata.GetOrAddGuid(SourceLinkKind),
            metadata.GetOrAddBlob(Encoding.UTF8.GetBytes(sourceLink)));
    var pdb = new PortablePdbBuilder(metadata, ImmutableArray.Create(new int[MetadataTokens.TableCount]), default);
    var bytes = new BlobBuilder();
    pdb.Serialize(bytes);
    return bytes.ToArray();
}

// The five libraries: each one's licence expression, the licence files it carries, and the Cornflower packages it needs.
partial class Program
{
    const string RepositoryUrl = "https://github.com/wdcossey/Cornflower";
    const string DefaultRepository = "wdcossey/Cornflower";
    static readonly Guid SourceLinkKind = new("CC110556-A091-4D38-9FEC-25AB9A351A6A");

    static readonly Package[] Packages =
    [
        new("Cornflower", "Apache-2.0", [], ["Cornflower.Controls", "Cornflower.Themes.Wp81"]),
        new("Cornflower.Controls", "Apache-2.0 AND ISC AND MIT", ["icons/Lucide/LICENSE"], []),
        new("Cornflower.Themes.Wp81", "Apache-2.0 AND OFL-1.1", ["fonts/Selawik/OFL.txt"], ["Cornflower.Controls"]),
        new("Cornflower.Themes.Wp81.DataGrid", "Apache-2.0", [], ["Cornflower.Themes.Wp81"]),
        new("Cornflower.Themes.Wp81.ColorPicker", "Apache-2.0", [], ["Cornflower.Themes.Wp81"]),
    ];
}

record Package(string Id, string Licence, string[] LicenceFiles, string[] Needs);

// What a fake package is made with: good for its Package unless a case changes one thing. NoLib, NoGroup and NoPdb leave
// out one framework's assembly, dependency group or pdb, and NoDocs its documentation file; ExtraLib, ExtraGroup and
// ExtraPdb add one for a framework the libraries don't have. DocsFor writes every documentation file for another
// assembly, or, as "<", as broken XML.
record Fake(string Licence, string[] Files, string[] Needs, string? Range, (string Id, string Range)[] Others, bool Readme,
    bool Commit, string? SourceLink, string? ReleaseNotes = null, string? NoLib = null, string? ExtraLib = null,
    string? NoGroup = null, string? NoPdb = null, string? ExtraGroup = null, string? ExtraPdb = null, string? NoDocs = null,
    string? DocsFor = null)
{
    // SourceLink at the commit the fake nuspec names, forty a's.
    public static Fake Good(Package package) => new(package.Licence, package.LicenceFiles, package.Needs, null, [], true, true,
        $$$"""{"documents":{"/_/*":"https://raw.githubusercontent.com/wdcossey/Cornflower/{{{new string('a', 40)}}}/*"}}""");
}
