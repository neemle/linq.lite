namespace LinqLite.Emit.Core;

// What the first loop of a segment reads.
internal sealed record SourceNode(SourceKind Kind, string Element);
