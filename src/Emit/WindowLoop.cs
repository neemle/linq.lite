using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A list window is read as the reference's MoveNext reads it: both tests before every element, no version check.
internal static class WindowLoop
{
    private const string Position = "position";
    private const string Last = "end";

    public static IEnumerable<CsStatement> Over(ChainShape shape, List<CsStatement> body) =>
        shape.Plan.Root == RootKind.Array ? OverArray(shape, body) : OverList(shape, body);

    private static CsStatement[] OverArray(ChainShape shape, List<CsStatement> body)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var position = Cs.Id(Position);
        var end = WindowTerminal.LastIndex(items.Member("Length"));
        var more = Cs.Binary(CsOperator.LessThanOrEqual, position, Cs.Id(Last));
        return
        [
            Cs.Var(Last, end),
            Loop(Cs.Id(WindowBounds.Min), more, [Read(shape, position), .. body]),
        ];
    }

    private static CsStatement[] OverList(ChainShape shape, List<CsStatement> body)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var position = Cs.Id(Position);
        var min = Cs.Id(WindowBounds.Min);
        var width = Cs.Binary(CsOperator.Subtract, Cs.Id(WindowBounds.Max), min);
        var inside = Cs.Binary(CsOperator.LessThanOrEqual, Unsigned(position), Unsigned(width));
        var held = Cs.Binary(
            CsOperator.LessThan, position, Cs.Binary(CsOperator.Subtract, items.Member("Count"), min));
        var at = Cs.Binary(CsOperator.Add, min, position);
        return
        [
            Loop(Cs.Literal(0), Cs.Binary(CsOperator.AndAlso, inside, held), [Read(shape, at), .. body]),
        ];
    }

    private static CsStatement Loop(CsExpression start, CsExpression more, CsStatement[] body)
    {
        var step = new Values<CsExpression>([Cs.PostIncrement(Cs.Id(Position))]);
        return Cs.For(Cs.ForVar(Position, start), more, step, Cs.Body(body));
    }

    private static CsStatement Read(ChainShape shape, CsExpression index) =>
        Cs.Local(shape.Element(0), FusedLoop.Item, NodeFactory.Index(Cs.Id(ChainShape.ItemsName), index));

    private static CsExpression Unsigned(CsExpression value) => NodeFactory.Cast(Cs.Type("uint"), value);
}
