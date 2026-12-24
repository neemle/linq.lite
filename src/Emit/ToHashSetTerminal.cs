using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// new HashSet<T>(source, comparer): an Add per element; a window is counted first and trimmed past a third filled.
internal static class ToHashSetTerminal
{
    private const string Capacity = "capacity";

    private const int ShrinkThreshold = 3;

    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit)
    {
        var set = Cs.Id(shape.Accumulator);
        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var comparer = Comparers(shape);
        // Only the window is an ICollection<T>: every other source grows the set from nothing.
        var counted = shape.State is { Kind: UnitKind.IListSkipTake };
        if (counted)
        {
            yield return Cs.Var(Capacity, Cs.Literal(0));
            yield return Cs.Block(
            [
                .. WindowTerminal.Counting(shape),
                Cs.Statement(Cs.Assign(Cs.Id(Capacity), Cs.Id(WindowTerminal.Count))),
            ]);
        }

        CsExpression[] arguments = counted ? [Cs.Id(Capacity), .. comparer] : comparer;
        yield return Cs.Local(type, shape.Accumulator, NodeFactory.New(type, arguments));
        var walked = SegmentWalk.Over(
            shape, shape.Stages, false, current => [Cs.Statement(set.Member("Add").Call(Cs.Id(current)))]);
        foreach (var statement in walked)
        {
            yield return statement;
        }

        if (counted)
        {
            yield return Trimmed(set);
        }

        foreach (var statement in exit.Answer(set))
        {
            yield return statement;
        }
    }

    public static CsExpression[] Comparers(ChainShape shape) =>
        TerminalForms.Comparer(shape.Plan.Terminal) is { } given ? [Cs.Id(given.Name)] : [];

    private static CsStatement Trimmed(CsExpression set)
    {
        var count = set.Member("Count");
        var held = set.Member("EnsureCapacity").Call(Cs.Literal(0));
        var filled = Cs.Binary(CsOperator.GreaterThan, count, Cs.Literal(0));
        var sparse = Cs.Binary(
            CsOperator.GreaterThan,
            Cs.Binary(CsOperator.Divide, held, count),
            Cs.Literal(ShrinkThreshold));
        return Cs.If(
            Cs.Binary(CsOperator.AndAlso, filled, sparse),
            Cs.Body(Cs.Statement(set.Member("TrimExcess").Call())));
    }
}
