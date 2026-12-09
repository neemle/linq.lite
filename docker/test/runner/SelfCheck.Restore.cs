using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;

namespace LinqRunner;

// The self-check of the restore path (LINQ-16, Restore.cs and the stage prologue in tools/RunnerTools.cs).
// RestoreChecks needs no engine and no network: the lock file reader and its hostile entries, the licence rule, and the fetch client against a listener on the loopback address, each negative with its positive control.
// RestoreEngine (full slice, hosted CI) runs the real path: the real feed, the pinned image, an offline locked-mode restore, and the refusals of a changed lock file, a missing lock file and a package list in a props file.
internal static partial class SelfCheck
{
    private const string GoodHash = "GWahN0drLkuwLRh0LEgs3UH2PQP1RQgJQRuiyA+FMq2hacsG/goiTNQX8a3iNgkCgkbL8rJzE4/ZoPLnoTTW+g==";

    private static string LockText(string id = "Example.Package", string version = "1.2.3", string hash = GoodHash, string type = "Direct", string lockVersion = "1") =>
        $"{{\"version\": {lockVersion}, \"dependencies\": {{\"net10.0\": {{\"{id}\": {{\"type\": \"{type}\", \"requested\": \"[{version}, )\", \"resolved\": \"{version}\", \"contentHash\": \"{hash}\"}}}}}}}}";

    private static byte[] Nupkg(string id, string version, string? licence, string nuspecName = "")
    {
        using var memory = new MemoryStream();
        using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, true))
        {
            var entry = zip.CreateEntry(nuspecName.Length == 0 ? id + ".nuspec" : nuspecName);
            using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
            writer.Write($"<?xml version=\"1.0\"?><package xmlns=\"http://schemas.microsoft.com/packaging/2012/06/nuspec.xsd\"><metadata><id>{id}</id><version>{version}</version>{licence}</metadata></package>");
        }
        return memory.ToArray();
    }

    // A listener on the loopback address that answers every request through a function; the client under test is pointed at it.
    private sealed class LoopbackFeed : IDisposable
    {
        private readonly HttpListener listener = new();
        private readonly Task loop;
        internal string BaseUrl { get; }
        internal List<string> Requests { get; } = [];

        internal LoopbackFeed(Func<string, (int Status, byte[] Body, string? Location, int DelayMs)> answer)
        {
            var probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            var port = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();
            BaseUrl = $"http://127.0.0.1:{port}/v3-flatcontainer/";
            listener.Prefixes.Add($"http://127.0.0.1:{port}/");
            listener.Start();
            loop = Task.Run(() =>
            {
                while (listener.IsListening)
                {
                    HttpListenerContext context;
                    try { context = listener.GetContext(); } catch (Exception) { return; }
                    var path = context.Request.Url!.AbsolutePath;
                    lock (Requests) Requests.Add(path);
                    var (status, body, location, delay) = answer(path);
                    if (delay > 0) Thread.Sleep(delay);
                    try
                    {
                        context.Response.StatusCode = status;
                        if (location != null) context.Response.RedirectLocation = location;
                        context.Response.ContentLength64 = body.Length;
                        context.Response.OutputStream.Write(body, 0, body.Length);
                        context.Response.Close();
                    }
                    catch (Exception) { }
                }
            });
        }

        public void Dispose() { try { listener.Stop(); listener.Close(); } catch (Exception) { } }
    }

    private static string FreshDirectory(string name)
    {
        var directory = Path.Combine(tmp, name);
        if (Directory.Exists(directory)) Directory.Delete(directory, true);
        Directory.CreateDirectory(directory);
        return directory;
    }

    private static void RestoreChecks()
    {
        // The real lock file of the tree reads as the one package it lists; every hostile variation of it is refused (one mutant per pattern).
        var real = File.ReadAllBytes(Path.Combine(root, "tests", "ComposerRestore", "packages.lock.json"));
        var (good, goodErrors) = Restore.Read("real", real);
        Require(goodErrors.Count == 0 && good.Count == 1 && good[0].Id == "Neemle.CSharpComposer" && good[0].Version == "0.7.1" && good[0].FileName == "Neemle.CSharpComposer.0.7.1.nupkg", "the committed lock file did not read as Neemle.CSharpComposer 0.7.1");
        Require(good[0].Url("https://example.test/f/") == "https://example.test/f/neemle.csharpcomposer/0.7.1/neemle.csharpcomposer.0.7.1.nupkg", "package url");
        var text = Encoding.UTF8.GetString(real);
        (string Name, string Text)[] hostile =
        [
            ("id with a path", text.Replace("\"Neemle.CSharpComposer\"", "\"../evil\"")),
            ("id with a slash", text.Replace("\"Neemle.CSharpComposer\"", "\"a/b\"")),
            ("id starting with a dot", text.Replace("\"Neemle.CSharpComposer\"", "\".hidden\"")),
            ("version with a path", text.Replace("\"resolved\": \"0.7.1\"", "\"resolved\": \"0.7.1/../../x\"")),
            ("version with a space", text.Replace("\"resolved\": \"0.7.1\"", "\"resolved\": \"0.7.1 \"")),
            ("version missing", text.Replace("\"resolved\": \"0.7.1\",", string.Empty)),
            ("hash too short", text.Replace(GoodHash[..20], GoodHash[..10])),
            ("hash with other characters", text.Replace(GoodHash[..8], "GWah N0d")),
            ("hash missing", Regex.Replace(text, ",\\s*\"contentHash\": \"[^\"]*\"", string.Empty)),
            ("unknown type", text.Replace("\"Direct\"", "\"Weird\"")),
            ("type missing", Regex.Replace(text, "\"type\": \"Direct\",\\s*", string.Empty)),
            ("lock file version 3", text.Replace("\"version\": 1", "\"version\": 3")),
            ("no dependencies object", text.Replace("\"dependencies\"", "\"deps\"")),
            ("not json", "{ not json"),
            ("an array", "[]"),
            ("nested too deep", new string('[', 40) + new string(']', 40)),
        ];
        foreach (var (name, mutated) in hostile)
        {
            var (_, errors) = Restore.Read("hostile", Encoding.UTF8.GetBytes(mutated));
            Require(errors.Count > 0, $"lock file mutant [{name}] was accepted");
        }
        Require(Restore.Read("big", new byte[Restore.MaxLockFileBytes + 1]).Errors.Count > 0, "an oversized lock file was accepted");
        var (project, projectErrors) = Restore.Read("project", Encoding.UTF8.GetBytes(LockText(type: "Project", hash: "none")));
        Require(project.Count == 0 && projectErrors.Count == 0, "an entry of type Project was not skipped");
        var (transitive, transitiveErrors) = Restore.Read("transitive", Encoding.UTF8.GetBytes(LockText(type: "Transitive")));
        Require(transitive.Count == 1 && transitiveErrors.Count == 0, "a transitive entry was not read");
        Pass("lock file reader: the committed lock file, 16 hostile variations (id, version, hash, type, version of the file, shape, depth) and an oversized file refused, Project skipped");

        // The plan over a tree: bin and obj are not read, equal duplicates join, a hash that differs for one id and version is refused, a link is refused.
        var planRoot = FreshDirectory("plan");
        void Write(string relative, string content) { var path = Path.Combine(planRoot, relative); Directory.CreateDirectory(Path.GetDirectoryName(path)!); File.WriteAllText(path, content); }
        Write("a/packages.lock.json", LockText());
        Write("b/packages.lock.json", LockText());
        Write("a/obj/packages.lock.json", "not json at all");
        Write("a/bin/packages.lock.json", "not json at all");
        var plan = Restore.Plan(planRoot);
        Require(plan.Errors.Count == 0 && plan.Packages.Count == 1, "plan over equal duplicates: " + string.Join("; ", plan.Errors));
        Write("c/packages.lock.json", LockText(hash: new string('A', 86) + "=="));
        Require(Restore.Plan(planRoot).Errors.Any(e => e.Contains("differs from another lock file", StringComparison.Ordinal)), "conflicting content hashes were accepted");
        Directory.Delete(Path.Combine(planRoot, "c"), true);
        File.CreateSymbolicLink(Path.Combine(planRoot, "d.lock"), Path.Combine(planRoot, "a", "packages.lock.json"));
        Directory.CreateDirectory(Path.Combine(planRoot, "d"));
        File.CreateSymbolicLink(Path.Combine(planRoot, "d", "packages.lock.json"), Path.Combine(planRoot, "a", "packages.lock.json"));
        Require(Restore.Plan(planRoot).Errors.Any(e => e.Contains("is a link", StringComparison.Ordinal)), "a lock file that is a link was accepted");
        Require(Restore.Plan(FreshDirectory("plan-empty")) is { Packages.Count: 0, Errors.Count: 0 }, "a tree without a lock file has a plan");
        Pass("plan: obj and bin ignored, equal duplicates join, conflicting hashes and a link refused, no lock file means no package and no feed");

        // The licence rule: OR is satisfied by any operand, AND needs all, anything unknown, WITH, '+' and malformed text fail closed.
        foreach (var accepted in new[] { "MIT", "Apache-2.0", "BSD-2-Clause", "BSD-3-Clause", "mit", "MIT OR GPL-3.0-only", "(MIT OR Apache-2.0) AND BSD-2-Clause", "MIT AND (Apache-2.0 OR GPL-2.0-only)" })
            Require(Restore.Accepts(accepted, out _), $"licence expression [{accepted}] was refused");
        foreach (var refused in new[] { "GPL-3.0-only", "MIT AND GPL-3.0-only", "(MIT", "MIT)", "MIT OR", "AND", "", "MIT WITH Classpath-exception-2.0", "MIT+", "Apache-2.0+", "MIT MIT", "LicenseRef-custom", "MIT OR WITH", "(GPL-2.0-only OR AGPL-3.0-only) AND MIT" })
            Require(!Restore.Accepts(refused, out var reason) && reason.Length > 0, $"licence expression [{refused}] was accepted or gave no reason");
        Pass("licence rule: MIT, Apache-2.0 and BSD accepted (OR any, AND all); GPL, WITH, '+', unknown and malformed expressions refused with a reason");

        var licences = FreshDirectory("licences");
        void Package(string id, string version, string? licence, string nuspecName = "") => File.WriteAllBytes(Path.Combine(licences, $"{id}.{version}.nupkg"), Nupkg(id, version, licence, nuspecName));
        Package("Mit.Pkg", "1.0.0", "<license type=\"expression\">MIT</license>");
        Package("Gpl.Pkg", "1.0.0", "<license type=\"expression\">GPL-3.0-only</license>");
        Package("Url.Pkg", "1.0.0", "<licenseUrl>https://licenses.nuget.org/MIT</licenseUrl>");
        Package("File.Pkg", "1.0.0", "<license type=\"file\">LICENSE.txt</license>");
        Package("Nested.Pkg", "1.0.0", "<license type=\"expression\">MIT</license>", "inner/Nested.Pkg.nuspec");
        File.WriteAllText(Path.Combine(licences, "Broken.Pkg.1.0.0.nupkg"), "not a zip");
        var set = new[] { "Mit.Pkg", "Gpl.Pkg", "Url.Pkg", "File.Pkg", "Nested.Pkg", "Broken.Pkg" }.Select(id => new Restore.Package(id, "1.0.0", GoodHash)).ToList();
        var refusals = Restore.CheckLicences(set, licences);
        Require(refusals.Count == 5 && !refusals.Any(r => r.Contains("Mit.Pkg", StringComparison.Ordinal)) && new[] { "Gpl.Pkg", "Url.Pkg", "File.Pkg", "Nested.Pkg", "Broken.Pkg" }.All(id => refusals.Any(r => r.StartsWith("runner: licence refused: " + id + " 1.0.0", StringComparison.Ordinal))), "licence refusals: " + string.Join(" | ", refusals));
        Pass("licence check over generated packages: MIT accepted; GPL, a licenseUrl alone, a licence file, a nested nuspec and a broken package each refused by name");

        // The fetch client against a loopback listener. Positive control first; then one mutant per refusal.
        var payload = Nupkg("Example.Package", "1.2.3", "<license type=\"expression\">MIT</license>");
        var package = new Restore.Package("Example.Package", "1.2.3", GoodHash);
        var okDirectory = FreshDirectory("fetch-ok");
        using (var feed = new LoopbackFeed(path => path == "/v3-flatcontainer/example.package/1.2.3/example.package.1.2.3.nupkg" ? (200, payload, null, 0) : (404, [], null, 0)))
        {
            var fetched = Restore.Fetch([package], feed.BaseUrl, okDirectory);
            Require(fetched.Ok && Directory.GetFiles(okDirectory).Select(Path.GetFileName).SequenceEqual(["Example.Package.1.2.3.nupkg"]) && File.ReadAllBytes(Path.Combine(okDirectory, "Example.Package.1.2.3.nupkg")).SequenceEqual(payload), "positive control: the package was not fetched byte for byte: " + fetched.Message);
            Require(feed.Requests.Count == 1 && feed.Requests[0] == "/v3-flatcontainer/example.package/1.2.3/example.package.1.2.3.nupkg", "the client asked for something other than the one package");
        }
        void Refused(string name, Func<string, (int Status, byte[] Body, string? Location, int DelayMs)> answer, string expected, TimeSpan? timeout = null, long? maxPackage = null, long? maxTotal = null, IReadOnlyList<Restore.Package>? packages = null)
        {
            var directory = FreshDirectory("fetch-" + name);
            using var feed = new LoopbackFeed(answer);
            var result = Restore.Fetch(packages ?? [package], feed.BaseUrl, directory, timeout, maxPackage, maxTotal);
            Require(!result.Ok && result.Message.StartsWith("runner: package fetch failed:", StringComparison.Ordinal) && result.Message.Contains(expected, StringComparison.Ordinal) && !result.Unreachable, $"fetch mutant [{name}]: {result.Ok} {result.Message}");
        }
        Refused("not found", _ => (404, [], null, 0), "answered 404");
        Refused("server error", _ => (500, [], null, 0), "answered 500");
        Refused("redirect", _ => (302, [], "http://127.0.0.1:1/elsewhere", 0), "redirect");
        Refused("redirect with a body", _ => (301, payload, "http://127.0.0.1:1/elsewhere", 0), "redirect");
        Refused("empty answer", _ => (200, [], null, 0), "empty answer");
        Refused("larger than the bound", _ => (200, payload, null, 0), "larger than the bound", maxPackage: payload.Length - 1);
        Refused("total larger than the bound", _ => (200, payload, null, 0), "larger than the bound", maxTotal: payload.Length + payload.Length / 2, packages: [package, new Restore.Package("Example.Package", "1.2.4", GoodHash)]);
        Refused("no answer in time", _ => (200, payload, null, 3000), "no answer within", timeout: TimeSpan.FromMilliseconds(700));
        var closed = new TcpListener(IPAddress.Loopback, 0);
        closed.Start();
        var closedPort = ((IPEndPoint)closed.LocalEndpoint).Port;
        closed.Stop();
        var unreachable = Restore.Fetch([package], $"http://127.0.0.1:{closedPort}/v3-flatcontainer/", FreshDirectory("fetch-closed"));
        Require(!unreachable.Ok && unreachable.Unreachable && unreachable.Message.StartsWith("runner: package feed unreachable:", StringComparison.Ordinal), "an unreachable host was not reported as unreachable: " + unreachable.Message);
        Require(Restore.FeedBase == "https://api.nuget.org/v3-flatcontainer/", "the production feed constant changed");
        Pass("fetch client against a loopback listener: one package byte for byte (positive control); 404, 500, redirects, empty, over the package bound, over the total bound, no answer in time and an unreachable host each refused");

        Require(Core.FeedMount("/tmp/x/feed") == "type=bind,src=/tmp/x/feed,dst=/feed,readonly", "the feed mount is not a read-only bind at /feed");
        Pass("the feed is mounted read-only at /feed");
        ExpectationChecks();
    }

    // Full slice, hosted: the whole path with the real feed. Needs the engine, the pinned image and the network of the host (the runner fetches; the containers do not have it).
    private static void RestoreEngine()
    {
        ExpectationEngine();
        var tree = MakeTree("restore-tree", withRestoreProject: true);
        UseSolution(tree, RestoreProject + "ComposerRestore.csproj");
        var lockPath = Path.Combine(tree, "tests", "ComposerRestore", "packages.lock.json");
        Require(File.Exists(lockPath), "the restore tree has no lock file");

        // Positive control: the real feed, the committed lock file, an offline locked-mode restore, then the build of the project that uses the package.
        var stub = MakeStub("stub-restore", "forward=1");
        var security = Stage(tree, "security", stub);
        Require(security.Code == 0 && security.Output.Contains("FEED: 1 packages", StringComparison.Ordinal) && security.Output.Contains("RESTORE: locked-mode restore from /feed passed; 1 lock files unchanged", StringComparison.Ordinal) && security.Output.Contains("resolved packages: 1", StringComparison.Ordinal), "the real path did not restore the package: " + Tail(security.Output));
        var runs = Calls(stub).Where(c => c[0] == "run").ToList();
        Require(runs.Count == 2 && string.Join(' ', runs[0]).Contains("dst=/feed,readonly", StringComparison.Ordinal) && !string.Join(' ', runs[1]).Contains("/feed", StringComparison.Ordinal) && runs.All(r => string.Join(' ', r).Contains("--network none", StringComparison.Ordinal)), "mounts of the stage and the verdict container: " + string.Join(" | ", runs.Select(r => string.Join(' ', r))));
        var lint = Stage(tree, "lint");
        Require(lint.Code == 0 && lint.Output.Contains("RESTORE: locked-mode restore from /feed passed", StringComparison.Ordinal), "lint over the restored package: " + Tail(lint.Output));
        Pass("hosted positive control: the package fetched by the runner restores offline in locked mode (security: one package) and the project that uses it builds clean (lint)");

        // A lock file whose content hash is not the package's: NuGet refuses it in the container (NU1403), the runner has no opinion about the hash.
        var original = File.ReadAllText(lockPath);
        File.WriteAllText(lockPath, original.Replace(GoodHash[..12], "AAAAAAAAAAAA"));
        var tampered = Stage(tree, "production");
        Require(tampered.Code != 0 && tampered.Output.Contains("NU1403", StringComparison.Ordinal), "a changed content hash was not refused by the locked restore: " + Tail(tampered.Output));
        File.WriteAllText(lockPath, original);

        // No lock file: no feed, and the project cannot restore its package offline.
        File.Delete(lockPath);
        var missing = Stage(tree, "production");
        Require(missing.Code != 0, "a project with a package and no lock file built");
        File.WriteAllText(lockPath, original);

        // A package list in a props file would give every project packages without a lock file of its own.
        var props = Path.Combine(tree, "Directory.Build.props");
        var propsOriginal = File.ReadAllText(props);
        File.WriteAllText(props, propsOriginal.Replace("</Project>", "  <ItemGroup><PackageReference Include=\"Neemle.CSharpComposer\" Version=\"0.7.1\" /></ItemGroup>\n</Project>"));
        var listed = Stage(tree, "production");
        Require(listed.Code != 0 && listed.Output.Contains("lists packages", StringComparison.Ordinal), "a package reference in a props file was accepted: " + Tail(listed.Output));
        File.WriteAllText(props, propsOriginal);

        // A project that references a package and has no lock file of its own while another project has one.
        var other = Path.Combine(tree, "tests", "ComposerRestore", "Other");
        Directory.CreateDirectory(other);
        File.WriteAllText(Path.Combine(other, "Other.csproj"), "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><OutputType>Exe</OutputType></PropertyGroup><ItemGroup><PackageReference Include=\"Neemle.CSharpComposer\" Version=\"0.7.1\" /></ItemGroup></Project>");
        File.WriteAllText(Path.Combine(other, "Program.cs"), "return 0;\n");
        var solution = Path.Combine(tree, "Linq.Lite.slnx");
        var solutionOriginal = File.ReadAllText(solution);
        File.WriteAllText(solution, solutionOriginal.Replace("</Solution>", $"<Project Path=\"{RestoreProject}Other/Other.csproj\" /></Solution>"));
        var unlocked = Stage(tree, "production");
        Require(unlocked.Code != 0 && unlocked.Output.Contains("has no packages.lock.json next to it", StringComparison.Ordinal), "a package reference without a lock file was accepted: " + Tail(unlocked.Output));
        File.WriteAllText(solution, solutionOriginal);
        Directory.Delete(other, true);

        var control = Stage(tree, "production");
        Require(control.Code == 0, "the restored tree no longer builds after the refusals: " + Tail(control.Output));
        Pass("hosted refusals: a changed content hash (NU1403), a missing lock file, a package list in a props file and a package reference without a lock file are each refused, and the tree builds again once restored");
    }
}
