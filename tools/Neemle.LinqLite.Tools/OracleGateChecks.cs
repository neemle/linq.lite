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
        var jit = (set.JitOn.PathOf(OracleArtifacts.Output), "jit on");
        var off = (set.AotOff.PathOf(OracleArtifacts.Output), "aot off");
        var on = (set.AotOn.PathOf(OracleArtifacts.Output), "aot on");
        return
        [
            .. Compare(jit, on, "NativeAOT on differs from JIT on"),
            .. Compare(off, on, "NativeAOT on differs from NativeAOT off"),
            .. CompactEquality(set),
        ];
    }

    public static IReadOnlyList<string> Switches(OracleArtifactSet set)
    {
        return [.. Saw(set.Default, "False"), .. Saw(set.Compact, "True")];
    }

    public static long DifferingRecords(OracleArtifactSet set)
    {
        var standard = File.ReadLines(set.AotOff.PathOf(OracleArtifacts.Output));
        var compact = File.ReadLines(set.CompactOff.PathOf(OracleArtifacts.Output));
        return standard.Zip(compact).LongCount(p => p.First != p.Second);
    }

    public static IEnumerable<string> OffEqualsOn(LoadedArtifact artifact)
    {
        var off = (artifact.PathOf(OracleArtifacts.OffOutput), "jit off");
        var on = (artifact.PathOf(OracleArtifacts.Output), "jit on");
        return Compare(off, on, $"{artifact.Slot}: JIT on differs from JIT off");
    }

    public static IReadOnlyList<string> Il(OracleArtifactSet set)
    {
        return set.Aot
            .Where(a => a.Fact(OracleArtifacts.IlFact) != "0")
            .Select(a => $"{a.Slot}: IL2xxx or IL3xxx warnings of the build: {Warnings(a)}, expected 0")
            .ToList();
    }

    public static string CountsOf(LoadedArtifact artifact)
    {
        return OracleCounts.LastLine(File.ReadAllText(artifact.PathOf(OracleArtifacts.Gen)));
    }

    private static IEnumerable<string> CompactEquality(OracleArtifactSet set)
    {
        var off = (set.CompactOff.PathOf(OracleArtifacts.Output), "aot compact off");
        var on = (set.CompactOn.PathOf(OracleArtifacts.Output), "aot compact on");
        return Compare(off, on, "with the compact System.Linq, NativeAOT on differs from NativeAOT off");
    }

    private static IEnumerable<string> Saw(IEnumerable<LoadedArtifact> artifacts, string expected)
    {
        return artifacts
            .Select(a => (a.Slot, Value: a.Fact(OracleArtifacts.SwitchFact) ?? NotRecorded))
            .Where(a => a.Value != expected)
            .Select(a => $"{a.Slot}: the run saw {OracleArtifacts.Switch}={a.Value.Safe()}, expected {expected}");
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
        (string Path, string Name) left,
        (string Path, string Name) right,
        string title)
    {
        if (File.ReadAllBytes(left.Path).AsSpan().SequenceEqual(File.ReadAllBytes(right.Path)))
        {
            yield break;
        }

        var la = File.ReadAllText(left.Path).Split('\n');
        var lb = File.ReadAllText(right.Path).Split('\n');
        var size = Math.Max(la.Length, lb.Length);
        var at = Enumerable.Range(0, size).FirstOrDefault(i => Line(la, i) != Line(lb, i), -1);
        yield return at < 0
            ? $"{title}: the bytes differ, the text does not"
            : Difference(title, (left.Name, Line(la, at)), (right.Name, Line(lb, at)));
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
