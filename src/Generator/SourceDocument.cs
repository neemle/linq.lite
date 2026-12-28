using LinqLite.Emit;

namespace LinqLite.Generator;

// No text, so no file: the failures name the chains left out, and a shared document without them is made apart.
internal sealed record SourceDocument(string Hint, string Text)
{
    public EquatableArray<ChainFailure> Failures { get; init; }
}
