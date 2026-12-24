using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

internal static partial class OraclePacker
{
    public static ArtifactManifest Pack(ArtifactIdentity identity, string work, string output, string program)
    {
        Validate(identity);
        Prepare(output);
        var required = OracleArtifacts.Required(identity.Kind);
        var files = required.Select(n => CopyOne(identity, work, output, n)).ToList();
        var facts = Facts(identity, work, program);
        files.AddRange(Tree(identity.Mode, work, output));
        var manifest = new ArtifactManifest(identity, files, facts);
        ManifestFiles.Write(output, OracleArtifacts.Manifest, manifest);
        return manifest;
    }

    private static void Validate(ArtifactIdentity identity)
    {
        var kinds = new[] { OracleArtifacts.Jit, OracleArtifacts.Aot, OracleArtifacts.AotCompact };
        var modes = new[] { OracleArtifacts.Off, OracleArtifacts.On };
        if (!kinds.Contains(identity.Kind))
        {
            throw new ToolFailure($"unknown kind {identity.Kind.Safe()}, expected one of {string.Join(", ", kinds)}");
        }

        if (!modes.Contains(identity.Mode))
        {
            throw new ToolFailure($"unknown mode {identity.Mode.Safe()}, expected one of {string.Join(", ", modes)}");
        }

        if (identity.Kind == OracleArtifacts.Jit && identity.Mode != OracleArtifacts.On)
        {
            throw new ToolFailure($"{OracleArtifacts.Jit} is packed for mode {OracleArtifacts.On} only");
        }

        if (string.IsNullOrWhiteSpace(identity.Channel) || string.IsNullOrWhiteSpace(identity.Commit))
        {
            throw new ToolFailure("the channel and the commit must not be empty");
        }
    }

    private static void Prepare(string output)
    {
        if (Directory.Exists(output) && Directory.EnumerateFileSystemEntries(output).Any())
        {
            throw new ToolFailure($"the output folder {output.Safe()} exists and is not empty, use a fresh folder");
        }

        Directory.CreateDirectory(output);
    }

    private static ArtifactFile CopyOne(ArtifactIdentity identity, string work, string output, string name)
    {
        var source = SourcePath(identity, work, name);
        if (!File.Exists(source))
        {
            throw new ToolFailure($"{name} is missing: expected at {source.Safe()}");
        }

        if (new FileInfo(source).Length == 0)
        {
            throw new ToolFailure($"{name} is empty: {source.Safe()}");
        }

        File.Copy(source, Path.Join(output, name));
        return ArtifactDigest.Describe(output, name);
    }

    private static string SourcePath(ArtifactIdentity identity, string work, string name)
    {
        if (name == OracleArtifacts.OffOutput)
        {
            return Path.Join(work, OracleArtifacts.Off, OracleArtifacts.Output);
        }

        var perMode = name is OracleArtifacts.Output or OracleArtifacts.Report;
        return perMode ? Path.Join(work, identity.Mode, name) : Path.Join(work, name);
    }

    private static Dictionary<string, string> Facts(ArtifactIdentity identity, string work, string program)
    {
        if (!File.Exists(program))
        {
            throw new ToolFailure($"the oracle program is missing: {program.Safe()}");
        }

        var gen = File.ReadAllText(Path.Join(work, OracleArtifacts.Gen));
        var facts = new Dictionary<string, string>
        {
            [OracleArtifacts.ProgramFact] = ArtifactDigest.Sha256(program),
            [OracleArtifacts.CountsFact] = OracleCounts.LastLine(gen),
            [OracleArtifacts.SwitchFact] = Seen(Path.Join(work, identity.Mode, OracleArtifacts.SwitchFile)),
        };
        if (OracleShardLine.Read(gen) is { } shard)
        {
            facts[OracleArtifacts.ShardFact] = OracleShardLine.Text(shard);
        }

        if (identity.Kind != OracleArtifacts.Jit)
        {
            AddInfo(facts, identity.Mode, Path.Join(work, OracleArtifacts.Log));
        }

        return facts;
    }

    // The value of the System.Linq switch that the run itself printed on standard error.
    private static string Seen(string path)
    {
        if (!File.Exists(path))
        {
            throw new ToolFailure($"{OracleArtifacts.SwitchFile} is missing: expected at {path.Safe()}");
        }

        var seen = File.ReadAllLines(path).Select(l => SwitchLine().Match(l)).Where(m => m.Success).ToList();
        return seen.Count == 1
            ? seen[0].Groups[1].Value
            : throw new ToolFailure($"{OracleArtifacts.SwitchFile} holds {seen.Count} switch lines, expected one");
    }

    private static void AddInfo(Dictionary<string, string> facts, string mode, string log)
    {
        var matches = File.ReadAllLines(log).Select(l => InfoLine().Match(l));
        var infos = matches.Where(m => m.Success && m.Groups[1].Value == mode).ToList();
        if (infos.Count != 1)
        {
            throw new ToolFailure($"{OracleArtifacts.Log} holds {infos.Count} info lines of mode {mode}, expected one");
        }

        facts[OracleArtifacts.InfoFact] = infos[0].Value;
        facts[OracleArtifacts.IlFact] = infos[0].Groups[2].Value;
    }

    private static List<ArtifactFile> Tree(string mode, string work, string output)
    {
        var directory = Path.Join(work, mode, "gen");
        var index = Index(directory);
        if (index.Count == 0)
        {
            return [];
        }

        GeneratedTree.WriteZip(directory, index, Path.Join(output, OracleArtifacts.TreeZip));
        ManifestFiles.Write(output, OracleArtifacts.TreeIndex, index);
        return
        [
            ArtifactDigest.Describe(output, OracleArtifacts.TreeZip),
            ArtifactDigest.Describe(output, OracleArtifacts.TreeIndex),
        ];
    }

    private static IReadOnlyList<ArtifactFile> Index(string directory)
    {
        try
        {
            return Directory.Exists(directory) ? GeneratedTree.Index(directory) : [];
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            throw new ToolFailure($"the generated tree cannot be read: {failure.Message.Safe()}");
        }
    }

    [GeneratedRegex(@"^\S+ (off|on): .*IL2xxx_IL3xxx_warnings=([0-9]+)$")]
    private static partial Regex InfoLine();

    [GeneratedRegex(@"^System\.Linq\.Enumerable\.IsSizeOptimized=(True|False)$")]
    private static partial Regex SwitchLine();
}
