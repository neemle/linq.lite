using System.Collections.Immutable;

namespace LinqLite.Integration;

public static class AllocationScanner
{
    public static ScanModel Scan(ImmutableArray<byte> bytes, ITypeFacts facts, string space, AllocCorpus corpus)
    {
        using var image = new IlImage(bytes);
        var analysis = new ImageAnalysis(image, facts, space);
        var traversal = new CallTraversal(analysis);
        var methods = Methods(image, AllocCorpusWriter.TypeName);
        var groups = ImmutableArray.CreateBuilder<ScanGroup>();
        var missed = corpus.NotCovered.ToBuilder();
        var unknown = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var group in corpus.Groups)
        {
            var entries = analysis.Called(methods[group.Method]).ToList();
            if (entries.Count == 0)
            {
                var subject = AllocCorpusWriter.Subject(group.Terminal, group.Root, group.Layout);
                missed.Add(new NotCovered(subject + " " + group.Chain, "no call into the generated namespace"));
                continue;
            }

            var walked = traversal.Walk(entries);
            unknown.UnionWith(walked.Unknown);
            groups.Add(new ScanGroup(group, walked.Sites));
        }

        return new ScanModel(groups.ToImmutable(), [.. unknown], missed.ToImmutable());
    }

    public static IReadOnlyDictionary<string, WalkResult> ScanMethods(
        ImmutableArray<byte> bytes,
        ITypeFacts facts,
        string space,
        string type)
    {
        using var image = new IlImage(bytes);
        var traversal = new CallTraversal(new ImageAnalysis(image, facts, space));
        return Methods(image, type).ToDictionary(method => method.Key, method => traversal.Walk([method.Value]));
    }

    private static Dictionary<string, int> Methods(IlImage image, string type) => image.Types.Values
        .Single(candidate => candidate.Name == type || candidate.Name.EndsWith("." + type, StringComparison.Ordinal))
        .Methods.ToDictionary(method => image.Methods[method].Name);
}
