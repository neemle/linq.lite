using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

namespace LinqRunner;

internal static class Cli
{
    private static string? cleanupDirectory;
    private static volatile bool interrupted;

    internal static int Run(string[] args)
    {
        if (!Core.TryValidate(args, out var word)) { Console.Error.WriteLine(Core.Usage); return 2; }
        var root = FindRoot();
        if (root == null) { Console.Error.WriteLine("runner: cannot locate the checkout (the binary must live in artifacts/runner of a checkout)"); return 1; }
        if (!Core.PathIsMountable(root)) { Console.Error.WriteLine("runner: unsupported checkout path (must be absolute, without commas or line breaks)"); return 1; }
        var stale = StaleBinary.Check(root);
        if (stale != null) { Console.Error.WriteLine(stale); return 1; }
        return word switch
        {
            "tripwire" => Tripwire.Run(root),
            "aot-demo" => Aot.Demo(root),
            "bench" => Aot.Measure(root).Code,
            "bench-publish" => Aot.Publish(root),
            "self-check" => SelfCheck.Run(root, SelfCheck.Slice.Full),
            "self-check-core" => SelfCheck.Run(root, SelfCheck.Slice.Core),
            "self-check-verdict" => SelfCheck.Run(root, SelfCheck.Slice.Verdict),
            _ => RunStage(root, word),
        };
    }

    // The binary is built into <checkout>/artifacts/runner; the checkout is the directory two levels up.
    internal static string? FindRoot()
    {
        var directory = Path.GetDirectoryName(Environment.ProcessPath);
        for (var i = 0; i < 6 && directory != null; i++, directory = Path.GetDirectoryName(directory))
            if (File.Exists(Path.Combine(directory, "docker", "test", "runner", "Pin.cs"))) return directory;
        return null;
    }

    private static bool TemporaryDirectoryUsable(string parent)
    {
        if (Core.PathIsMountable(parent)) return true;
        Console.Error.WriteLine(
            "runner: unsupported temporary directory (must be absolute, without commas or line breaks)");
        return false;
    }

    internal static string TempBase() => (Environment.GetEnvironmentVariable("TMPDIR") is { Length: > 0 } t ? t : "/tmp").TrimEnd('/') is { Length: > 0 } b ? b : "/tmp";

    // Image preparation: daemon reachable, image present (the ONLY pull is of the pinned digest, only when absent), identity line printed.
    internal static bool PrepareImage()
    {
        if (DockerClient.Capture("info").Code != 0) { Console.Error.WriteLine("runner: Docker daemon unavailable"); return false; }
        if (DockerClient.Capture("image", "inspect", Pin.ImageRef).Code != 0 && DockerClient.Capture("pull", "-q", Pin.ImageRef).Code != 0)
        { Console.Error.WriteLine("runner: image pull failed"); return false; }
        var inspect = DockerClient.Capture("image", "inspect", "--format", "{{.Id}}", Pin.ImageRef);
        if (inspect.Code != 0) { Console.Error.WriteLine("runner: image inspect failed"); return false; }
        var id = inspect.Out.TrimEnd('\n');
        if (!Core.IsImageId(id)) { Console.Error.WriteLine("runner: unexpected image reference"); return false; }
        Console.WriteLine($"IMAGE: ref={Pin.ImageRef} id={id}");
        return true;
    }

    // The signal thread and the main thread both clean up. The second caller must WAIT for the first to finish removing, otherwise the signal handler
    // (or Main returning) ends the process while the other thread is still deleting and leaves the directory behind.
    private static readonly object cleanupLock = new();

    private static void Cleanup()
    {
        lock (cleanupLock)
        {
            var directory = cleanupDirectory;
            cleanupDirectory = null;
            if (directory == null) return;
            // Test seam for the self-check: a slow removal makes the signal thread and the main thread overlap deterministically.
            // Capped at 5 s; anything that is not a plain non-negative integer means no delay.
            var delay = int.TryParse(Environment.GetEnvironmentVariable("LINQ_RUNNER_TEST_CLEANUP_DELAY_MS"), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var requested) ? Math.Min(requested, 5000) : 0;
            if (delay > 0) Thread.Sleep(delay);
            try { Directory.Delete(directory, true); } catch (Exception) { }
            if (Directory.Exists(directory)) Console.Error.WriteLine($"runner: results directory not removed: {directory}");
        }
    }

    [DllImport("libc", SetLastError = true)] private static extern int kill(int pid, int signal);

    private static int RunStage(string root, string stage)
    {
        // HUP, INT and TERM stop the running container (the docker client forwards TERM) and remove the results directory.
        using var hup = PosixSignalRegistration.Create(PosixSignal.SIGHUP, OnSignal);
        using var interrupt = PosixSignalRegistration.Create(PosixSignal.SIGINT, OnSignal);
        using var terminate = PosixSignalRegistration.Create(PosixSignal.SIGTERM, OnSignal);
        try
        {
            var parent = Path.Combine(TempBase(), "linq12." + Guid.NewGuid().ToString("N")[..8]);
            if (!TemporaryDirectoryUsable(parent)) return 1;
            if (!PrepareImage()) return 1;
            string results, tool;
            try
            {
                // The parent is private (0700, owned by the invoker). Only the LEAF mounted writable into container 1 is world-writable: container
                // 1 runs as root without CAP_DAC_OVERRIDE, and a non-root invoker's private directory would be unusable for it. The tool directory is a
                // sibling that is mounted read-only, never inside the writable leaf.
                cleanupDirectory = parent; // armed before the directory exists, so a signal at any point removes what was created
                Directory.CreateDirectory(parent, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
                results = Path.Combine(parent, "results");
                tool = Path.Combine(parent, "tool");
                Directory.CreateDirectory(results);
                File.SetUnixFileMode(results, (UnixFileMode)0b111_111_111);
                Directory.CreateDirectory(tool);
                File.SetUnixFileMode(tool, (UnixFileMode)0b111_101_101);
                foreach (var name in StaleBinary.Names("runner/tools/"))
                {
                    var path = Path.Combine(tool, name["runner/tools/".Length..]);
                    File.WriteAllBytes(path, StaleBinary.Read(name) ?? throw new InvalidOperationException("tool missing"));
                    File.SetUnixFileMode(path, (UnixFileMode)0b110_100_100);
                }
            }
            catch (Exception) { Console.Error.WriteLine("runner: cannot create results directory"); return 1; }

            // Packages (LINQ-16): the packages that the committed lock files list are fetched by this host process into a per-run directory that holds no repository file; the stage mounts it read-only at /feed and
            // restores from it in locked mode. A tree without a package gets no /feed and runs as before.
            string? feed = null;
            try
            {
                var (packages, planErrors) = Restore.Plan(root);
                if (planErrors.Count > 0) { foreach (var error in planErrors) Console.Error.WriteLine("runner: lock file refused: " + error); return 1; }
                if (packages.Count > 0)
                {
                    feed = Path.Combine(parent, "feed");
                    Directory.CreateDirectory(feed);
                    File.SetUnixFileMode(feed, (UnixFileMode)0b111_101_101);
                    var fetched = Restore.Fetch(packages, Restore.FeedBase, feed);
                    if (!fetched.Ok) { Console.Error.WriteLine(fetched.Message); return 1; }
                    var refused = Restore.CheckLicences(packages, feed);
                    if (refused.Count > 0) { foreach (var line in refused) Console.Error.WriteLine(line); return 1; }
                    Console.WriteLine($"FEED: {fetched.Message}, licences accepted, mounted read-only at /feed");
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Console.Error.WriteLine("runner: cannot prepare the package feed: " + e.GetType().Name); return 1; }

            var shardStage = Core.ShardStages.Contains(stage);
            var exchange = stage is "unit" or "security" || shardStage;
            var resultsDestination = "/tmp/results-" + Path.GetFileName(parent);
            var mounts = new List<string> { Core.Mount(root, "/source", true), Core.Mount(tool, "/tool", true) };
            if (feed != null) mounts.Add(Core.FeedMount(feed));
            if (exchange) mounts.Add(Core.Mount(results, resultsDestination, false));
            if (stage == "integration-gate")
            {
                // The shard files of the shard jobs (written by this runner into artifacts/shards, or downloaded there by the workflow), read-only.
                var shards = Path.Combine(root, "artifacts", "shards");
                if (!Directory.Exists(shards)) { Console.Error.WriteLine("runner: artifacts/shards does not exist: run the integration-1 ... integration-" + Core.ShardCount + " stages first"); return 1; }
                mounts.Add(Core.Mount(shards, "/shards", true));
            }
            var command = new List<string> { "dotnet", "run", "/tool/RunnerTools.cs", "--", "stage", stage };
            if (exchange) command.Add(resultsDestination);
            var (status, output) = DockerClient.Stream(Core.ContainerArgv(Pin.ImageRef, mounts, command, interactive: false));
            if (interrupted) { Cleanup(); return 130; }
            if (status is 125 or 126 or 127 && !output.StartsWith("RUNNER-STAGE-START", StringComparison.Ordinal) && !output.Contains("\nRUNNER-STAGE-START"))
                Console.Error.WriteLine($"runner: docker run failed (exit {status})");
            if (status == 0 && stage == "integration-gate" && !WriteDocuments(root, output)) return 1;
            if (status == 0 && shardStage)
            {
                // The shard file is data of a container that ran the corpus: one regular file of the expected name and a bounded size, copied byte for byte (the gate parses and checks it).
                var source = Path.Combine(results, $"shard-{stage[^1]}.json");
                var info = new FileInfo(source);
                if (!info.Exists || info.LinkTarget != null || info.Length is 0 or > 64 * 1024 * 1024) { Console.Error.WriteLine("runner: the shard file is missing, a link or of an unexpected size"); return 1; }
                var destination = Path.Combine(root, "artifacts", "shards");
                Directory.CreateDirectory(destination);
                File.WriteAllBytes(Path.Combine(destination, info.Name), File.ReadAllBytes(source));
                Console.WriteLine($"SHARD-FILE: artifacts/shards/{info.Name} ({info.Length} bytes)");
            }
            else if (status == 0 && exchange)
            {
                // A fresh second container: no repository, no network, results and the same embedded tool both READ-ONLY, console on stdin.
                var verdict = Core.ContainerArgv(Pin.ImageRef, [Core.Mount(results, "/results", true), Core.Mount(tool, "/tool", true)],
                    ["dotnet", "run", "/tool/RunnerTools.cs", "--", "verdict", stage == "unit" ? "trx-verified" : "packages"], interactive: true);
                var (check, _) = DockerClient.Stream(verdict, output);
                if (check != 0) { status = check; Console.Error.WriteLine("runner: result verification failed"); }
            }
            return status;
        }
        finally { Cleanup(); }
    }

    // The gate prints the generated conformance matrix and the corpus status report between marker lines; the runner (not the container) writes them to artifacts/spec, where the workflow uploads them and the publication
    // puts them beside the benchmark report. Informational documents: bounded size, text only, never compared with anything committed.
    private static bool WriteDocuments(string root, string output)
    {
        var text = output.Replace("\r", string.Empty);
        var directory = Path.Combine(root, "artifacts", "spec");
        Directory.CreateDirectory(directory);
        foreach (var (begin, end, name) in new[] { ("SPEC MATRIX DOCUMENT BEGIN", "SPEC MATRIX DOCUMENT END", "spec-conformance.md"), ("CORPUS STATUS REPORT BEGIN", "CORPUS STATUS REPORT END", "corpus-status.md") })
        {
            var from = text.IndexOf("\n" + begin + "\n", StringComparison.Ordinal);
            var to = from < 0 ? -1 : text.IndexOf("\n" + end, from, StringComparison.Ordinal);
            if (from < 0 || to < 0 || to - from > 16 * 1024 * 1024) { Console.Error.WriteLine($"runner: the gate output has no usable block {begin}"); return false; }
            var body = text[(from + begin.Length + 2)..(to + 1)];
            File.WriteAllText(Path.Combine(directory, name), body);
            Console.WriteLine($"GENERATED-DOCUMENT: artifacts/spec/{name} ({body.Length} characters)");
        }
        return true;
    }

    private static void OnSignal(PosixSignalContext context)
    {
        context.Cancel = true;
        interrupted = true;
        if (DockerClient.Running is { HasExited: false } process) kill(process.Id, 15);
        Cleanup();
        Environment.Exit(130);
    }
}
