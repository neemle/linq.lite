namespace LinqLite.Emit.Core;

// What the first loop of a segment reads; Location is the call of a generated root, Collection the type of a list.
internal sealed record SourceNode(
    SourceKind Kind,
    string Element,
    Location? Location = null,
    CollectionRoot? Collection = null);
