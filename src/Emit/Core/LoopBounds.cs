using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// The positions a loop by index reads: from Start, or the first, below End, in turn or from the last one back.
internal readonly record struct LoopBounds(CsExpression? Start, CsExpression End, bool FromEnd);
