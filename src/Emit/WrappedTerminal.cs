using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A root and one item: the count is known, and the list takes the root in one bulk copy, as the reference does.
internal static class WrappedTerminal
{
    private const string Size = "size";
    private const string Whole = "whole";
    private const string Span = "span";
    private const string Root = "root";

    public static IEnumerable<CsStatement> Count(ChainShape shape) => [Cs.Return(OneMore(Length(shape)))];

    public static IEnumerable<CsStatement> ToList(ChainShape shape)
    {
        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var list = Cs.Id(shape.Accumulator);
        var whole = Cs.Id(Whole);
        yield return Cs.Var(Size, Length(shape));
        yield return Cs.Var(Whole, OneMore(Cs.Id(Size)));
        yield return Cs.Local(type, shape.Accumulator, NodeFactory.New(type, whole));
        yield return Cs.Statement(ToListNames.Marshal("SetCount").Call(list, whole));
        yield return Cs.Var(Span, ToListNames.Marshal("AsSpan").Call(list));
        // A read-only span takes a covariant array, which a span refuses.
        var readOnly = Cs.Generic("global::System.ReadOnlySpan", shape.Element(0));
        yield return Cs.Local(readOnly, Root, Cs.Id(ChainShape.ItemsName));
        foreach (var statement in Filled(shape))
        {
            yield return statement;
        }

        yield return Cs.Return(list);
    }

    private static CsStatement[] Filled(ChainShape shape)
    {
        var segments = Segment.Of(shape.Plan);
        var span = Cs.Id(Span);
        var copy = Cs.Id(Root).Member("CopyTo");
        if (segments[0].Link is { } first)
        {
            var rest = span.Member("Slice").Call(Cs.Literal(1));
            return [Cs.Statement(copy.Call(rest)), Put(shape, Cs.Literal(0), first)];
        }

        return [Cs.Statement(copy.Call(span)), Put(shape, Cs.Id(Size), segments[1].Link!.Value)];
    }

    private static CsStatement Put(ChainShape shape, CsExpression position, int link) =>
        Cs.Statement(Cs.Assign(NodeFactory.Index(Cs.Id(Span), position), Cs.Id(shape.Local(link))));

    private static CsExpression Length(ChainShape shape) =>
        Cs.Id(ChainShape.ItemsName).Member(shape.LengthMember);

    // No T[] or List<T> is long enough to overflow, and a consumer may check arithmetic.
    private static CsExpression OneMore(CsExpression length) =>
        NodeFactory.Unchecked(Cs.Binary(CsOperator.Add, length, Cs.Literal(1)));
}
