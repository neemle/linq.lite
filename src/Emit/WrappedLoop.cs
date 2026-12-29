using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A chain that adds elements, part by part in its order: what a link adds runs the links behind that link alone.
internal static class WrappedLoop
{
    private const string At = "at";
    private const string Enumerator = "enumerator";

    public static IEnumerable<CsStatement> Over(
        ChainShape shape,
        List<CsStatement> body,
        Func<int, CsStatement?>? whole) => Segment.Of(shape.Plan).SelectMany(segment => segment.Link is { } link
            ? Added(shape, link, body, whole)
            : FusedLoop.OverRoot(shape, body));

    public static CsExpression Length(ChainShape shape, int link)
    {
        var operand = Cs.Id(shape.Local(link));
        return IsList(shape, link)
            ? NodeFactory.Cast(Interface("ICollection", shape, link), operand).Member("Count")
            : operand.Member("Length");
    }

    private static IEnumerable<CsStatement> Added(
        ChainShape shape,
        int link,
        List<CsStatement> body,
        Func<int, CsStatement?>? whole)
    {
        if (shape.IsSequence(link) && link == shape.Stages - 1 && whole?.Invoke(link) is { } taken)
        {
            return [taken];
        }

        var before = new List<CsStatement>();
        var name = FusedLoop.Between(shape, 0..(link + 1), FusedLoop.Item, false, before);
        var behind = body.GetRange(before.Count, body.Count - before.Count);
        CsBody Run(CsExpression element) =>
            Cs.Body([Cs.Local(shape.Element(link + 1), name, element), .. behind]);
        var left = SkipTakeLoop.Left(shape, link);
        return !shape.IsSequence(link) ? [Item(shape, link, left, Run)]
            : IsList(shape, link) ? Enumerated(shape, link, left, Run)
            : [Indexed(shape, link, left, Run)];
    }

    private static CsStatement Item(ChainShape shape, int link, CsExpression? left, Func<CsExpression, CsBody> run)
    {
        var once = Cs.DoWhile(run(Cs.Id(shape.Local(link))), Cs.Literal(false));
        return left is null ? once : Cs.If(left, Cs.Body(once));
    }

    private static CsStatement Indexed(ChainShape shape, int link, CsExpression? left, Func<CsExpression, CsBody> run)
    {
        var operand = Cs.Id(shape.Local(link));
        var at = Cs.Id(At + link);
        var inside = Cs.Binary(CsOperator.LessThan, at, operand.Member("Length"));
        var step = new Values<CsExpression>([Arithmetic.Next(at)]);
        return Cs.For(
            NodeFactory.Counter(At + link, Cs.Literal(0)),
            FusedLoop.Limited(left, inside),
            step,
            run(NodeFactory.Index(operand, at)));
    }

    private static IEnumerable<CsStatement> Enumerated(
        ChainShape shape,
        int link,
        CsExpression? left,
        Func<CsExpression, CsBody> run)
    {
        CsExpression operand = Cs.Id(shape.Local(link));
        var read = shape.IteratesSpan ? ToListNames.Marshal("AsSpan").Call(operand)
            : link == 0 ? operand
            : NodeFactory.Cast(Interface("IEnumerable", shape, link), operand);
        var enumerator = Cs.Id(Enumerator + link);
        var walked = Cs.While(
            FusedLoop.Limited(left, enumerator.Member("MoveNext").Call()),
            run(enumerator.Member("Current")));
        yield return Cs.Local(Walker(shape, link), Enumerator + link, read.Member("GetEnumerator").Call());
        yield return shape.IteratesSpan
            ? walked
            : Cs.Try(Cs.Body(walked), null, Cs.Body(Cs.Statement(enumerator.Member("Dispose").Call())));
    }

    private static CsType Walker(ChainShape shape, int link) =>
        shape.IteratesSpan ? NodeFactory.Enumerator(ToListNames.SpanOver(shape.HeldType(link)))
        : link == 0 ? NodeFactory.Enumerator(shape.HeldType(link))
        : Interface("IEnumerator", shape, link);

    private static CsType Interface(string name, ChainShape shape, int link) =>
        Cs.Generic("global::System.Collections.Generic." + name, shape.Element(link));

    private static bool IsList(ChainShape shape, int link) => shape.Plan.Stages[link].OperandRoot == RootKind.List;
}
