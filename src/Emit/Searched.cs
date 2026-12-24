using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The reference's search of a source that is none of its iterators: an IList<T> by its indexer, else its enumerator.
internal static class Searched
{
    private const string Listed = "listed";
    private const string Held = "count";
    private const string Current = "current";

    public static CsStatement First(
        ChainShape shape,
        CsExpression source,
        Func<CsExpression, IEnumerable<CsStatement>> found)
    {
        var listed = Cs.Id(Listed);
        var some = Cs.Binary(CsOperator.GreaterThan, listed.Member("Count"), Cs.Literal(0));
        var front = Cs.If(some, Cs.Body([.. found(NodeFactory.Index(listed, Cs.Literal(0)))]));
        var enumerator = Cs.Id(FusedLoop.Enumerator);
        var next = Cs.If(
            enumerator.Member("MoveNext").Call(),
            Cs.Body([.. found(enumerator.Member("Current"))]));
        return Cs.If(IsListed(shape, source), Cs.Body(front), Cs.Block(Enumerating(shape, source, next)));
    }

    public static CsStatement Last(
        ChainShape shape,
        CsExpression source,
        Func<CsExpression, IEnumerable<CsStatement>> found)
    {
        var listed = Cs.Id(Listed);
        var count = Cs.Id(Held);
        var at = Cs.Binary(CsOperator.Subtract, count, Cs.Literal(1));
        CsStatement[] back =
        [
            Cs.Var(Held, listed.Member("Count")),
            Cs.If(
                Cs.Binary(CsOperator.GreaterThan, count, Cs.Literal(0)),
                Cs.Body([.. found(NodeFactory.Index(listed, at))])),
        ];
        var enumerator = Cs.Id(FusedLoop.Enumerator);
        var current = Cs.Id(Current);
        var more = enumerator.Member("MoveNext").Call();
        var scan = Cs.DoWhile(Cs.Body(Cs.Statement(Cs.Assign(current, enumerator.Member("Current")))), more);
        var ran = Cs.If(
            more,
            Cs.Body([Cs.Local(Wrapping.Element(shape), Current, NodeFactory.NullForgiving(NodeFactory.Default())),
                scan, .. found(current)]));
        return Cs.If(IsListed(shape, source), Cs.Body(back), Cs.Block(Enumerating(shape, source, ran)));
    }

    public static CsStatement Enumerating(ChainShape shape, CsExpression source, params CsStatement[] body)
    {
        var enumerator = Cs.Local(
            Wrapping.Of("IEnumerator", shape), FusedLoop.Enumerator, source.Member("GetEnumerator").Call());
        return Cs.Using(enumerator, Cs.Body(body));
    }

    public static CsExpression IsListed(ChainShape shape, CsExpression source) =>
        NodeFactory.Is(source, Cs.DeclarationPattern(Wrapping.Of("IList", shape), Listed));

    public static IEnumerable<CsStatement> Discarded(CsExpression value) =>
        [Cs.Statement(Cs.Assign(Cs.Id("_"), value))];
}
