using System.Text;

namespace LinqRunner;

// The pure core: argument validation, argv builders and the verdict-independent helpers. Nothing here starts a process or touches the disk,
// so the self-check can assert it without an engine.
internal static class Core
{
    internal static readonly string[] Stages = ["lint", "unit", "integration", "production", "security"];
    internal static readonly string[] Extras = ["self-check", "self-check-core", "self-check-verdict", "tripwire", "aot-bootstrap", "aot-proof"];
    internal const string Usage = "Usage: linq-runner {lint|unit|integration|production|security|self-check|self-check-core|self-check-verdict|tripwire|aot-bootstrap|aot-proof}";

    // Closed vocabulary, exactly one argument, checked before any process is started.
    internal static bool TryValidate(string[] args, out string word)
    {
        word = string.Empty;
        if (args.Length != 1) return false;
        if (!Stages.Contains(args[0], StringComparer.Ordinal) && !Extras.Contains(args[0], StringComparer.Ordinal)) return false;
        word = args[0];
        return true;
    }

    internal static bool IsStage(string word) => Stages.Contains(word, StringComparer.Ordinal);

    // `docker run --mount` splits on commas and a path with one cannot be quoted safely there.
    internal static bool PathIsMountable(string path) => path.Length > 0 && path[0] == '/' && !path.Contains(',') && !path.Contains('\n') && !path.Contains('\r');

    private static readonly string[] Isolation =
    [
        "--network", "none", "--pull", "never", "--cap-drop", "ALL", "--security-opt", "no-new-privileges", "--pids-limit", "512", "--memory", "4g",
        "-e", "DOTNET_CLI_TELEMETRY_OPTOUT=1", "-e", "DOTNET_NOLOGO=1",
    ];

    // Every stage and verdict container is built here, from the pinned reference, with the same constant flags.
    internal static List<string> ContainerArgv(string image, IEnumerable<string> mounts, IEnumerable<string> command, bool interactive)
    {
        var argv = new List<string> { "run", "--rm" };
        if (interactive) argv.Add("-i");
        argv.AddRange(Isolation);
        foreach (var mount in mounts) { argv.Add("--mount"); argv.Add(mount); }
        argv.Add(image);
        argv.AddRange(command);
        return argv;
    }

    internal static string Mount(string source, string destination, bool readOnly) => $"type=bind,src={source},dst={destination}{(readOnly ? ",readonly" : string.Empty)}";

    internal static bool IsImageId(string id)
    {
        if (!id.StartsWith("sha256:", StringComparison.Ordinal)) return false;
        var hex = id["sha256:".Length..];
        return hex.Length == 64 && hex.All(Uri.IsHexDigit);
    }

    // A mountinfo line is "id parent major:minor root mountpoint options ...".
    internal static IEnumerable<(string Point, string Options)> Mounts(IEnumerable<string> mountinfo)
    {
        foreach (var line in mountinfo)
        {
            var fields = line.Split(' ');
            if (fields.Length >= 6) yield return (fields[4], fields[5]);
        }
    }

    internal static bool IsUnder(string point, string prefix) => point == prefix || point.StartsWith(prefix + "/", StringComparison.Ordinal);

    internal static IEnumerable<string> WritableMountsUnder(IEnumerable<string> mountinfo, string prefix) =>
        Mounts(mountinfo).Where(m => IsUnder(m.Point, prefix) && !m.Options.Split(',').Contains("ro")).Select(m => m.Point);

    // Length-safe one-record-per-call log used by the docker stub (spaces, newlines and leading dashes survive).
    internal static string EncodeCall(IReadOnlyList<string> args)
    {
        var text = new StringBuilder();
        foreach (var arg in args) text.Append(Encoding.UTF8.GetByteCount(arg)).Append(':').Append(arg).Append('\n');
        return text.Append('\n').ToString();
    }

    internal static List<List<string>> DecodeCalls(byte[] log)
    {
        var calls = new List<List<string>>();
        var current = new List<string>();
        var index = 0;
        while (index < log.Length)
        {
            if (log[index] == (byte)'\n') { calls.Add(current); current = new List<string>(); index++; continue; }
            var colon = Array.IndexOf(log, (byte)':', index);
            var length = int.Parse(Encoding.ASCII.GetString(log, index, colon - index));
            current.Add(Encoding.UTF8.GetString(log, colon + 1, length));
            index = colon + 1 + length + 1;
        }
        return calls;
    }
}
