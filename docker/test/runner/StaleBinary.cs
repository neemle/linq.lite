using System.Reflection;

namespace LinqRunner;

// The binary embeds a byte-exact copy of every file under docker/test/runner/. Any difference to the checkout means the runner was changed
// after it was built: fail closed before any container starts. It guards a forgotten rebuild, not a replaced binary.
internal static class StaleBinary
{
    private const string Prefix = "runner/";

    internal static IEnumerable<string> Names(string prefix) => Assembly.GetExecutingAssembly().GetManifestResourceNames().Where(n => n.StartsWith(prefix, StringComparison.Ordinal));

    internal static byte[]? Read(string name)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
        if (stream == null) return null;
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return memory.ToArray();
    }

    internal static string? Check(string root)
    {
        const string message = "runner: runner binary is stale; rebuild with the bootstrap in docker/test/README.md";
        var directory = Path.Combine(root, "docker", "test", "runner");
        var embedded = Assembly.GetExecutingAssembly().GetManifestResourceNames().Where(n => n.StartsWith(Prefix, StringComparison.Ordinal)).ToHashSet(StringComparer.Ordinal);
        var present = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(directory, file).Replace('\\', '/');
            if (relative.Split('/').Any(part => part is "bin" or "obj")) continue;
            var name = Prefix + relative;
            present.Add(name);
            if (!embedded.Contains(name)) return message;
            var expected = Read(name);
            if (expected == null || !expected.AsSpan().SequenceEqual(File.ReadAllBytes(file))) return message;
        }
        return embedded.SetEquals(present) ? null : message;
    }
}
