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

    public static CsStatement[] Stepped(
        ChainShape shape,
        CsExpression? limit,
        CsExpression kept,
        List<CsStatement> body)
    {
        var at = Cs.Binary(CsOperator.Add, Cs.Id(WindowBounds.Min), Cs.PostIncrement(kept));
        CsStatement[] taken = [Read(shape, at), .. body];
        if (shape.Plan.Root != RootKind.Array)
        {
            return [Cs.While(Limited(limit, Held(kept)), Cs.Body(taken))];
        }

        var position = Cs.Binary(CsOperator.Add, Cs.Id(WindowBounds.Min), kept);
        var more = Cs.Binary(CsOperator.LessThanOrEqual, position, Cs.Id(Last));
        var end = WindowTerminal.LastIndex(Cs.Id(ChainShape.ItemsName).Member("Length"));
        return [Cs.Var(Last, end), Cs.While(Limited(limit, more), Cs.Body(taken))];
    }

    private static CsExpression Held(CsExpression position)
    {
        var min = Cs.Id(WindowBounds.Min);
        var width = Cs.Binary(CsOperator.Subtract, Cs.Id(WindowBounds.Max), min);
        var inside = Cs.Binary(CsOperator.LessThanOrEqual, NodeFactory.Unsigned(position), NodeFactory.Unsigned(width));
        var count = Cs.Id(ChainShape.ItemsName).Member("Count");
        var left = NodeFactory.Unchecked(Cs.Binary(CsOperator.Subtract, count, min));
        return Cs.Binary(CsOperator.AndAlso, inside, Cs.Binary(CsOperator.LessThan, position, left));
    }

    private static CsStatement[] OverArray(ChainShape shape, CsExpression? limit, List<CsStatement> body)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var position = Cs.Id(Position);
        var end = WindowTerminal.LastIndex(items.Member("Length"));
        var more = Cs.Binary(CsOperator.LessThanOrEqual, position, Cs.Id(Last));
        return
        [
            Cs.Var(Last, end),
            Loop(Cs.Id(WindowBounds.Min), Limited(limit, more), [Read(shape, position), .. body]),
        ];
    }

    private static CsStatement[] OverList(ChainShape shape, CsExpression? limit, List<CsStatement> body)
    {
        var position = Cs.Id(Position);
        var at = Cs.Binary(CsOperator.Add, Cs.Id(WindowBounds.Min), position);
        return
        [
            Loop(Cs.Literal(0), Limited(limit, Held(position)), [Read(shape, at), .. body]),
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
