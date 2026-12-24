using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A list window is read as the reference's MoveNext reads it: both tests before every element, no version check.
internal static class WindowLoop
{
    private const string Position = "position";
    private const string Last = "end";

    public static IEnumerable<CsStatement> Over(ChainShape shape, CsExpression? limit, List<CsStatement> body) =>
        shape.Plan.Root == RootKind.Array ? OverArray(shape, limit, body) : OverList(shape, limit, body);

    private static CsStatement[] OverArray(ChainShape shape, CsExpression? limit, List<CsStatement> body)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var position = Cs.Id(Position);
        var end = WindowTerminal.LastIndex(items.Member("Length"));
        var more = Cs.Binary(CsOperator.LessThanOrEqual, position, Cs.Id(Last));
        return
        [
            Cs.Var(Last, end),
            Loop(Cs.Id(WindowBounds.Min), Limited(limit, more), ReadOnce.Into(Read(shape, position), body)),
        ];
    }

    private static CsStatement[] OverList(ChainShape shape, CsExpression? limit, List<CsStatement> body)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var position = Cs.Id(Position);
        var min = Cs.Id(WindowBounds.Min);
        var width = Cs.Binary(CsOperator.Subtract, Cs.Id(WindowBounds.Max), min);
        var inside = Cs.Binary(CsOperator.LessThanOrEqual, NodeFactory.Unsigned(position), NodeFactory.Unsigned(width));
        var left = NodeFactory.Unchecked(Cs.Binary(CsOperator.Subtract, items.Member("Count"), min));
        var held = Cs.Binary(CsOperator.LessThan, position, left);
        var at = Cs.Binary(CsOperator.Add, min, position);
        var more = Limited(limit, Cs.Binary(CsOperator.AndAlso, inside, held));
        return
        [
            Loop(Cs.Literal(0), more, ReadOnce.Into(Read(shape, at), body)),
        ];
    }

    private static CsExpression Limited(CsExpression? limit, CsExpression more) =>
        limit is null ? more : Cs.Binary(CsOperator.AndAlso, limit, more);

    private static CsStatement Loop(CsExpression start, CsExpression more, CsStatement[] body)
    {
        var step = new Values<CsExpression>([Cs.PostIncrement(Cs.Id(Position))]);
        return Cs.For(Cs.ForVar(Position, start), more, step, Cs.Body(body));
    }

    private static CsStatement Read(ChainShape shape, CsExpression index) =>
        Cs.Local(shape.Element(0), FusedLoop.Item, NodeFactory.Index(Cs.Id(ChainShape.ItemsName), index));
}
