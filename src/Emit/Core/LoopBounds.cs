using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// The positions a loop by index reads, from Start below End or back; Live bounds each turn by the count as well.
internal readonly record struct LoopBounds(CsExpression? Start, CsExpression End, bool FromEnd, bool Live = false);
