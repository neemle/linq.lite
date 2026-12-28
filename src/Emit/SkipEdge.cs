namespace LinqLite.Emit;

// A way to a form; Place is the link set on it where the counts behind a filter begin, or -1.
internal readonly record struct SkipEdge(SkipForm Form, int Place);
