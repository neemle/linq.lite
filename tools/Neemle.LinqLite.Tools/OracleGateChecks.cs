using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class OracleGateChecks
{
    private const string NotRecorded = "not recorded";

    public static void Require(IReadOnlyList<string> problems)
    {
        if (problems.Count > 0)
        {
            throw new ToolFailure(string.Join('\n', problems.Select(p => $"FAIL {p}")));
        }
    }

    public static IReadOnlyList<string> Files(OracleArtifactSet set)
    {
        return set.All.SelectMany(Files).ToList();
    }

    public static IReadOnlyList<string> Agreement(OracleArtifactSet set)
    {
        var problems = new List<string>();
        var programs = set.All
            .Select(a => (a.Slot, Value: a.Fact(OracleArtifacts.ProgramFact) ?? NotRecorded))
            .ToList();
        if (programs.Any(p => p.Value == NotRecorded) || programs.Select(p => p.Value).Distinct().Count() != 1)
        {
            problems.Add($"the artifacts were not built from one oracle program ({Listed(programs)})");
        }

        var counts = set.All.Select(a => (a.Slot, Value: CountsOf(a))).ToList();
        if (counts.Select(c => c.Value).Distinct().Count() != 1)
        {
            problems.Add($"the count lines of the generator differ ({Listed(counts)})");
        }

        return problems;
    }

    public static IReadOnlyList<string> Lines(OracleArtifactSet set)
    {
        return Lines(set.All, OracleCounts.Records(CountsOf(set.JitOn)));
    }

    public static IReadOnlyList<string> Lines(IReadOnlyList<LoadedArtifact> artifacts, long records)
    {
        return artifacts
            .Select(a => (a.Slot, Lines: OracleCounts.Lines(a.PathOf(OracleArtifacts.Output))))
            .Where(o => o.Lines != records)
            .Select(o => $"{o.Slot}: the output holds {o.Lines} records, the generator printed {records}")
            .ToList();
    }

    public static IReadOnlyList<string> Equality(OracleArtifactSet set)
    {
        return
        [
            .. Compare(set.JitOn, set.AotOn, "NativeAOT on differs from JIT on", "jit on", "aot on"),
            .. Compare(set.AotOff, set.AotOn, "NativeAOT on differs from NativeAOT off", "aot off", "aot on"),
        ];
    }

    public static IReadOnlyList<string> Il(OracleArtifactSet set)
    {
        return new[] { set.AotOff, set.AotOn }
            .Where(a => a.Fact(OracleArtifacts.IlFact) != "0")
            .Select(a => $"{a.Slot}: IL2xxx or IL3xxx warnings of the build: {Warnings(a)}, expected 0")
            .ToList();
    }

    public static string CountsOf(LoadedArtifact artifact)
    {
        return OracleCounts.LastLine(File.ReadAllText(artifact.PathOf(OracleArtifacts.Gen)));
    }

    private static string Warnings(LoadedArtifact artifact)
    {
        return (artifact.Fact(OracleArtifacts.IlFact) ?? NotRecorded).Safe();
    }

    private static string Listed(IEnumerable<(string Slot, string Value)> values)
    {
        return string.Join("; ", values.Select(v => $"{v.Slot.Safe()}: {v.Value.Safe()}"));
    }

    public static IEnumerable<string> Files(LoadedArtifact artifact)
    {
        var required = OracleArtifacts.Required(artifact.Manifest.Identity.Kind);
        foreach (var name in required.Where(n => !artifact.Lists(n)))
        {
            yield return $"{artifact.Slot}: {name} is not listed in the manifest";
        }

        var problems = artifact.Manifest.Files.Select(f => Problem(artifact, f)).OfType<string>();
        foreach (var problem in problems)
        {
            yield return $"{artifact.Slot}: {problem}";
        }
    }

    private static string? Problem(LoadedArtifact artifact, ArtifactFile file)
    {
        if (file.Path != Path.GetFileName(file.Path))
        {
            return $"{file.Path.Safe()} is not a plain file name";
        }

        var path = artifact.PathOf(file.Path);
        if (!File.Exists(path))
        {
            return $"{file.Path.Safe()} is missing";
        }

        if (new FileInfo(path).Length != file.Bytes || ArtifactDigest.Sha256(path) != file.Sha256)
        {
            return $"{file.Path.Safe()} was altered after it was packed (bytes or sha256 differ from the manifest)";
        }

        return file.Bytes == 0 ? $"{file.Path.Safe()} is empty" : null;
    }

    private static IEnumerable<string> Compare(
        LoadedArtifact left,
        LoadedArtifact right,
        string title,
        string leftName,
        string rightName)
    {
        var a = left.PathOf(OracleArtifacts.Output);
        var b = right.PathOf(OracleArtifacts.Output);
        if (File.ReadAllBytes(a).AsSpan().SequenceEqual(File.ReadAllBytes(b)))
        {
            yield break;
        }

        var la = File.ReadAllText(a).Split('\n');
        var lb = File.ReadAllText(b).Split('\n');
        var size = Math.Max(la.Length, lb.Length);
        var at = Enumerable.Range(0, size).FirstOrDefault(i => Line(la, i) != Line(lb, i), -1);
        yield return at < 0
            ? $"{title}: the bytes differ, the text does not"
            : Difference(title, (leftName, Line(la, at)), (rightName, Line(lb, at)));
    }

    private static string Difference(string title, (string Name, string Text) left, (string Name, string Text) right)
    {
        var record = left.Text.Split('\t')[0].Safe();
        var lines = $"\n  {left.Name}: {left.Text.Safe()}\n  {right.Name}: {right.Text.Safe()}";
        return $"{title}: first differing record {record}{lines}";
    }

    private static string Line(string[] lines, int index)
    {
        return index < lines.Length ? lines[index] : "(no line)";
    }
}
