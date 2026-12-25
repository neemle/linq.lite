using System.Collections.Concurrent;
using System.Collections.Immutable;
using LinqLite.Emit;
using LinqLite.Generator;
using Microsoft.CodeAnalysis;
using Neemle.LinqLite.Tools;

namespace LinqLite.Integration.Tests;

// The generic chains of one terminal, compiled optimized with the generator on and read as IL.
internal static class GenericScan
{
    // The time of a compilation grows faster than its chains, so a terminal is compiled in batches.
    public const int Batch = 64;

    private static readonly ConcurrentDictionary<TerminalKind, Lazy<ChainReading>> Read = new();

    public static ChainReading Of(TerminalKind terminal) =>
        Read.GetOrAdd(terminal, wanted => new Lazy<ChainReading>(() => Whole(wanted))).Value;

    public static ImmutableArray<CorpusChain> Chains(TerminalKind terminal) => Written(terminal).Chains;

    public static ChainReading Run(IReadOnlyCollection<CorpusChain> chains)
    {
        var parts = chains.Where(chain => !chain.Rejected).Chunk(Batch).Select(Compiled).ToList();
        var rejected = chains.Where(chain => chain.Rejected).ToList();
        return new ChainReading(
            [.. parts.SelectMany(part => part.Sites)],
            [.. Accepted(rejected), .. parts.SelectMany(part => part.Uncovered)]);
    }

    // A shape the corpus cannot write is named in the red run, so the rest of its terminal is still read.
    private static (ImmutableArray<CorpusChain> Chains, ImmutableArray<string> Unwritten) Written(
        TerminalKind terminal)
    {
        var chains = new List<CorpusChain>();
        var unwritten = new List<string>();
        foreach (var shape in CorpusShapes.All.Where(shape => shape.Terminal == terminal))
        {
            try
            {
                chains.Add(ChainWriter.Write(shape));
            }
            catch (NotSupportedException unsupported)
            {
                unwritten.Add("no generic text for " + shape.Key + ": " + unsupported.Message);
            }
        }

        return (
            [.. chains.DistinctBy(chain => string.Concat(chain.Methods.Select(method => method.Text)))],
            [.. unwritten]);
    }

    private static ChainReading Whole(TerminalKind terminal)
    {
        var (chains, unwritten) = Written(terminal);
        var reached = chains.Select(chain => chain.Methods[0].Cell.Shape.Root).ToHashSet();
        var bare = Enum.GetNames<RootKind>()
            .Where(root => !reached.Contains(root))
            .Select(root => "no generic chain reaches " + terminal + " over " + root);
        var read = Run(chains);
        return read with { Uncovered = [.. unwritten, .. read.Uncovered, .. bare] };
    }

    private static IEnumerable<string> Accepted(List<CorpusChain> rejected)
    {
        if (rejected.Count == 0)
        {
            return [];
        }

        var source = CorpusSource.Of(rejected);
        var errors = Errors(Harness.Compiled([source.Text]).Output.GetDiagnostics()).ToList();
        return source.Methods
            .GroupBy(method => method.Chain)
            .Where(chain => !errors.Any(error =>
                chain.Any(method => method.Span.Contains(error.Location.SourceSpan))))
            .Select(chain => "written as invalid C# but the compiler accepts it: " + chain.Key.Label);
    }

    private static ChainReading Compiled(CorpusChain[] chains)
    {
        var source = CorpusSource.Of(chains);
        var image = Harness.Image([source.Text]);
        var errors = Errors(image.Diagnostics).ToList();
        if (errors.Count > 0)
        {
            return Without(chains, source, image.Output.SyntaxTrees.First(), errors);
        }

        var report = image.Report.Where(item => item.Id != ReportDescriptors.SummaryId).ToList();
        var listed = new List<ListedChain>();
        var unnamed = new List<string>();
        foreach (var (entry, chain, cell, span) in source.Methods)
        {
            var named = report.Where(item => span.Contains(item.Location.SourceSpan)).ToList();
            if (named.Count == 0)
            {
                unnamed.Add("the interception report does not name " + chain.Label + " in " + entry.Method);
            }

            var accepted = named.Exists(item => item.Id == ReportDescriptors.InterceptedId);
            listed.Add(new ListedChain(entry, cell, accepted, chain.Label));
        }

        var reading = ChainReading.Of(image.Bytes, Emitter.GeneratedNamespace, listed);
        return reading with { Uncovered = [.. unnamed, .. reading.Uncovered] };
    }

    // A chain that does not compile is named and left out, so the rest of its batch is still read.
    private static ChainReading Without(
        CorpusChain[] chains, CorpusSource source, SyntaxTree written, List<Diagnostic> errors)
    {
        var failing = source.Methods
            .Where(method => errors.Any(error => error.Location.SourceTree == written
                && method.Span.Contains(error.Location.SourceSpan)))
            .Select(method => method.Chain)
            .ToHashSet();
        if (failing.Count == 0)
        {
            return new ChainReading([], ["the corpus does not compile: " + errors[0]]);
        }

        var rest = chains.Where(chain => !failing.Contains(chain)).ToArray();
        var read = rest.Length == 0 ? new ChainReading([], []) : Compiled(rest);
        var named = failing.Select(chain => "the corpus does not compile " + chain.Label + ": " + errors[0]);
        return read with { Uncovered = [.. named, .. read.Uncovered] };
    }

    private static IEnumerable<Diagnostic> Errors(IEnumerable<Diagnostic> diagnostics) =>
        diagnostics.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
}
