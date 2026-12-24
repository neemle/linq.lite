using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The count System.Linq reads without enumerating a state that has one.
internal static class CheapCount
{
    // A Select over an IList<T> that is no array and no List<T> has its count too.
    public static bool Known(ChainShape shape) =>
        shape.State is { CheapCount: true } or { Kind: UnitKind.IndexedSelect };

    public static (IEnumerable<CsStatement> Counting, CsExpression Whole) Of(ChainShape shape)
    {
        if (shape.IsWindow)
        {
            return (WindowTerminal.Counting(shape), Cs.Id(WindowTerminal.Count));
        }

        return shape.State!.HasWrapper
            ? WrappedTerminal.Cheap(shape.Before(shape.TerminalIndex, TerminalKind.Count))
            : ([], WrappedTerminal.Length(shape));
    }
}
