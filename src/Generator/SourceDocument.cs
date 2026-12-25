using LinqLite.Emit;

namespace LinqLite.Generator;

// With failures there is no text: the chains are reported and no file is added.
internal sealed record SourceDocument(string Hint, string Text)
{
    public EquatableArray<ChainFailure> Failures { get; init; }
}
