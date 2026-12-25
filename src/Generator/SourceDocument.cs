using LinqLite.Emit;

namespace LinqLite.Generator;

// No text, so no file: with failures the chains are reported; without, the check of the model's names refused them.
internal sealed record SourceDocument(string Hint, string Text)
{
    public EquatableArray<ChainFailure> Failures { get; init; }
}
