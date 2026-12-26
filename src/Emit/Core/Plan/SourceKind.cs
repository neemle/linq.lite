namespace LinqLite.Emit.Core;

// ListLike is a list subclass or interface; Buffer is what a barrier hands to the next segment.
internal enum SourceKind
{
    Array,
    List,
    ListLike,
    Range,
    Repeat,
    Collection,
    Enumerable,
    Buffer,
}
