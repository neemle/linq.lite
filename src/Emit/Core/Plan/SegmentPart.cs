namespace LinqLite.Emit.Core;

// A part beside the source: the rest of the body runs again over an item or an operand, before the source or after.
internal sealed record SegmentPart(int Link, bool Before, string Local, string Element, SourceKind? Operand = null);
