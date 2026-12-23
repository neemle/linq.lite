using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace Neemle.LinqLite.Tools;

internal static class OracleTreeReport
{
    public static string Build(string channel, LoadedArtifact jit, LoadedArtifact aot)
    {
        var title = $"generated tree, JIT on against NativeAOT on, channel {channel.Safe()}";
        var left = Read(jit);
        var right = Read(aot);
        if (left.Index is null || right.Index is null)
        {
            return $"{title}: not compared; JIT on: {left.Reason}; NativeAOT on: {right.Reason}\n";
        }

        var own = left.Index.ToDictionary(f => f.Path, StringComparer.Ordinal);
        var other = right.Index.ToDictionary(f => f.Path, StringComparer.Ordinal);
        var both = own.Keys.Where(other.ContainsKey).Order(StringComparer.Ordinal).ToList();
        var differing = both.Where(p => own[p].Sha256 != other[p].Sha256).ToList();
        var onlyJit = own.Keys.Where(p => !other.ContainsKey(p)).Order(StringComparer.Ordinal).ToList();
        var onlyAot = other.Keys.Where(p => !own.ContainsKey(p)).Order(StringComparer.Ordinal).ToList();
        return Text(title, both.Count, differing, onlyJit, onlyAot);
    }

    private static string Text(
        string title,
        int compared,
        List<string> differing,
        List<string> onlyJit,
        List<string> onlyAot)
    {
        var identical = differing.Count + onlyJit.Count + onlyAot.Count == 0;
        var verdict = identical ? "byte-identical" : "not identical";
        var text = new StringBuilder($"{title}: {verdict}, {compared} files compared, ");
        text.Append($"{differing.Count} differ, {onlyJit.Count} only in JIT on, ");
        text.Append($"{onlyAot.Count} only in NativeAOT on\n");
        differing.ForEach(p => text.Append($"  differs: {p.Safe()}\n"));
        onlyJit.ForEach(p => text.Append($"  only in JIT on: {p.Safe()}\n"));
        onlyAot.ForEach(p => text.Append($"  only in NativeAOT on: {p.Safe()}\n"));
        return text.ToString();
    }

    private static (IReadOnlyList<ArtifactFile>? Index, string Reason) Read(LoadedArtifact artifact)
    {
        if (!artifact.Lists(OracleArtifacts.TreeIndex))
        {
            return (null, "no index of the generated tree in the artifact");
        }

        try
        {
            var read = ManifestFiles.ReadAll<ArtifactFile[]>(artifact.Folder, OracleArtifacts.TreeIndex);
            var problem = Problem(read);
            return problem is null ? (read[0], "") : (null, problem);
        }
        catch (Exception failure) when (failure is JsonException or IOException or ToolFailure)
        {
            return (null, $"the index is not readable ({failure.Message.Safe()})");
        }
    }

    private static string? Problem(IReadOnlyList<ArtifactFile[]> read)
    {
        if (read.Count != 1)
        {
            return "the index file is missing";
        }

        if (read[0].Any(f => f is null || f.Path is null || f.Sha256 is null))
        {
            return "the index holds an entry without a path or without a digest";
        }

        var unique = read[0].Select(f => f.Path).Distinct().Count() == read[0].Length;
        return unique ? null : "the index lists a path twice";
    }
}
