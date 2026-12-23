using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class DemoPacker
{
    public static IReadOnlyList<ArtifactManifest> Pack(
        string kind,
        string channel,
        string commit,
        string directory,
        string? log)
    {
        Validate(kind, channel, commit);
        var manifests = DemoArtifacts.Modes
            .Select(mode => Describe(new ArtifactIdentity(kind, channel, mode, commit), directory, log))
            .ToList();
        foreach (var manifest in manifests)
        {
            ManifestFiles.Write(Path.Join(directory, manifest.Identity.Mode), OracleArtifacts.Manifest, manifest);
        }

        return manifests;
    }

    private static void Validate(string kind, string channel, string commit)
    {
        if (!DemoArtifacts.Kinds.Contains(kind))
        {
            var expected = string.Join(", ", DemoArtifacts.Kinds);
            throw new ToolFailure($"unknown kind {kind.Safe()}, expected one of {expected}");
        }

        if (string.IsNullOrWhiteSpace(channel) || string.IsNullOrWhiteSpace(commit))
        {
            throw new ToolFailure("the channel and the commit must not be empty");
        }
    }

    private static ArtifactManifest Describe(ArtifactIdentity identity, string directory, string? log)
    {
        var folder = Path.Join(directory, identity.Mode);
        if (!Directory.Exists(folder))
        {
            throw new ToolFailure($"the folder of mode {identity.Mode} is missing: {folder.Safe()}");
        }

        if (File.Exists(Path.Join(folder, OracleArtifacts.Manifest)))
        {
            throw new ToolFailure($"{folder.Safe()} holds a {OracleArtifacts.Manifest} already, use a fresh folder");
        }

        var files = Names(identity.Kind, folder).Select(n => ArtifactDigest.Describe(folder, n)).ToList();
        var facts = new Dictionary<string, string>();
        if (identity.Kind == DemoArtifacts.Aot && log is not null)
        {
            facts[DemoArtifacts.InfoFact] = DemoBuildLog.Info(log, identity.Mode);
        }

        return new ArtifactManifest(identity, files, facts);
    }

    private static IReadOnlyList<string> Names(string kind, string folder)
    {
        var main = DemoArtifacts.MainFile(kind);
        var path = Path.Join(folder, main);
        if (!File.Exists(path))
        {
            throw new ToolFailure($"{main} is missing in {folder.Safe()}");
        }

        if (new FileInfo(path).Length == 0)
        {
            throw new ToolFailure($"{main} is empty in {folder.Safe()}");
        }

        return kind == DemoArtifacts.Aot ? [main] : Tree(folder);
    }

    private static List<string> Tree(string folder)
    {
        var root = Path.Join(folder, DemoArtifacts.JitFolder);
        var files = Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories);
        var names = files.Select(f => Path.GetRelativePath(folder, f).Replace('\\', '/'));
        return names.Order(StringComparer.Ordinal).ToList();
    }
}
