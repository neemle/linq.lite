using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class StepClass
{
    public const string Release = "Release";
    public const string Spare = "_spare";
    public const string Previous = "_prev";

    private const string Name = "Step";
    private const string Link = "StepLink";
    private const string Sibling = "Sibling";
    private const string Next = "Next";
    private const string Selector = "selector";
    private const string Predicate = "predicate";
    private const int SpareLimit = 8;

    public static string Method(int stage) => "Where" + stage;

    public static CsType Of(string element) => Cs.Generic(Name, TypeText.Parse(element));

    public static CsType Type(ChainShape shape) => Of(shape.SignatureText(shape.SelectStage + 1));

    public static IEnumerable<int> Held(ChainShape shape) => shape.Steps
        ? Enumerable.Range(shape.SelectStage + 1, shape.Stages - shape.SelectStage - 1)
            .Where(stage => shape.Plan.Stages[stage].Operator == OperatorKind.Where)
        : [];

    public static IEnumerable<CsTypeDeclaration> Declarations(IReadOnlyList<ChainShape> carriers)
    {
        if (!carriers.Any(carrier => carrier.Steps))
        {
            yield break;
        }

        if (carriers.Count > 1)
        {
            yield return Cs.Document(Emitter.Version).Class(Link).Modifier("file").Abstract()
                .Field(Cs.Nullable(Cs.Type(Link)), Sibling).Internal().End()
                .End().Build().Types[0];
        }

        yield return Declaration(carriers);
    }

    public static TypeBuilder<FileBuilder> AddTo(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        type = type.Method(Cs.Type("void"), Release).Public().Override()
            .Body([.. CarrierRelease.Statements(shape, NodeFactory.This())]).End();
        foreach (var stage in shape.HeldWheres)
        {
            type = type.Method(Cs.Type("void"), Method(stage)).Public().Override()
                .Parameter(shape.SignatureDelegate(stage), Predicate)
                .Body(StageBuilder.Store(shape, NodeFactory.This(), stage, Predicate)).End();
        }

        if (shape.Next is { } next)
        {
            return AddNext(type, shape, next);
        }

        return shape.Carriers.Count > 1 ? AddLast(type, shape) : type;
    }

    public static IEnumerable<CsStatement> Interceptor(ChainShape shape, int stage, string argument)
    {
        var up = Cs.Id("up");
        var type = Of(shape.SignatureText(stage));
        foreach (var statement in Taken(shape, stage, argument, type))
        {
            yield return statement;
        }

        yield return NullCheck(up, argument);
        yield return Cs.Statement(up.Member(Method(stage)).Call(Cs.Id(argument)));
        yield return Cs.Return(Cs.Id("source"));
    }

    public static IEnumerable<CsStatement> Chained(ChainShape shape, int stage, string argument)
    {
        var up = Cs.Id("up");
        var type = Of(shape.SignatureText(stage));
        foreach (var statement in Taken(shape, stage, argument, type))
        {
            yield return statement;
        }

        yield return NullCheck(up, argument);
        yield return Cs.Return(up.Member(Next).Call(Cs.Id(argument)));
    }

    private static IEnumerable<CsStatement> Taken(ChainShape shape, int stage, string argument, CsType type)
    {
        var source = Cs.Id("source");
        if (!EmptyArray.Applies(shape))
        {
            yield return Cs.Local(type, "up", NodeFactory.Cast(type, source));
            yield break;
        }

        yield return Cs.Local(Cs.Nullable(type), "up", NodeFactory.As(type, source));
        yield return EmptyArray.Passed(shape, stage, argument, Cs.Id("up"));
    }

    private static CsTypeDeclaration Declaration(IReadOnlyList<ChainShape> carriers)
    {
        var item = Cs.TypeParameter("T");
        var type = Cs.Document(Emitter.Version).Class(Name).Modifier("file").Abstract().Generic("T");
        type = carriers.Count > 1 ? type.Base(Cs.Type(Link)) : type;
        type = type.Base(Cs.Generic("IEnumerable", item))
            .Method(Cs.Type("void"), Release).Public().Abstract().End();
        if (carriers.Count > 1)
        {
            type = type.Method(Cs.Generic("IEnumerable", Cs.TypeParameter("U")), Next).Public().Abstract().Generic("U")
                .Parameter(TypeText.Parse("global::System.Func<T, U>"), Selector).End();
        }

        foreach (var stage in carriers.SelectMany(carrier => carrier.HeldWheres))
        {
            type = type.Method(Cs.Type("void"), Method(stage)).Public().Virtual()
                .Parameter(TypeText.Parse("global::System.Func<T, bool>"), Predicate)
                .Body(Cs.Throw(NodeFactory.New(Cs.Type("NotSupportedException")))).End();
        }

        type = type.Add(CarrierBuilder.Enumerator(Cs.Generic("IEnumerator", item), Cs.Generic("IEnumerable", item)));
        return type.Add(CarrierBuilder.Enumerator(Cs.Type("IEnumerator"), Cs.Type("IEnumerable")))
            .End().Build().Types[0];
    }

    private static CsStatement NullCheck(CsExpression up, string argument) => Cs.If(
        Cs.Binary(CsOperator.Equal, Cs.Id(argument), Cs.Literal(null)),
        Cs.Body(Cs.Statement(up.Member(Release).Call()), ArgumentChecks.Throw(argument)));

    private static TypeBuilder<FileBuilder> AddLast(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        var function = TypeText.Parse("global::System.Func<" + shape.SignatureText(shape.SelectStage + 1) + ", U>");
        return type.Method(Cs.Generic("IEnumerable", Cs.TypeParameter("U")), Next).Public().Override().Generic("U")
            .Parameter(function, Selector)
            .Body(Cs.Throw(NodeFactory.New(Cs.Type("NotSupportedException")))).End();
    }

    private static TypeBuilder<FileBuilder> AddNext(TypeBuilder<FileBuilder> type, ChainShape shape, ChainShape next)
    {
        var stage = next.SelectStage;
        var output = next.SignatureText(stage + 1);
        return type.Method(Cs.Generic("IEnumerable", TypeText.Parse(output)), Next).Public().Override()
            .Generic(output)
            .Parameter(shape.SignatureDelegate(stage), Selector)
            .Body([.. Making(next, stage)]).End();
    }

    private static IEnumerable<CsStatement> Making(ChainShape next, int stage)
    {
        var self = NodeFactory.This();
        var link = Cs.Id("link");
        var chain = Cs.Id("chain");
        var hops = Cs.Id("hops");
        var type = next.Carrier;
        yield return Cs.Local(Cs.Nullable(Cs.Type(Link)), "link", self.Member(Spare));
        yield return Cs.Local(Cs.Nullable(type), "chain", Cs.Literal(null));
        yield return Cs.Local(Cs.Type("int"), "hops", Cs.Literal(0));
        yield return Cs.While(
            Cs.Binary(CsOperator.NotEqual, link, Cs.Literal(null)),
            Cs.Body(
                Cs.Statement(Cs.Assign(chain, NodeFactory.As(type, link))),
                Cs.If(Cs.Binary(CsOperator.NotEqual, chain, Cs.Literal(null)), Cs.Body(Cs.Break())),
                Cs.Statement(Cs.Assign(link, link.Member(Sibling))),
                Cs.Statement(Cs.PostIncrement(hops))));
        yield return Cs.If(
            Cs.Binary(CsOperator.Equal, chain, Cs.Literal(null)),
            Cs.Body(
                Cs.Statement(Cs.Assign(chain, NodeFactory.New(type))),
                Cs.Statement(Cs.Assign(chain.Member(Previous), self)),
                Cached(self, chain, hops, type)));
        yield return StageBuilder.Store(next, chain, stage, Selector);
        yield return Cs.Return(chain);
    }

    private static CsStatement Cached(CsExpression self, CsExpression chain, CsExpression hops, CsType type)
    {
        var room = Cs.Binary(CsOperator.LessThan, hops, Cs.Literal(SpareLimit));
        var live = Cs.Unary(CsOperator.Not, NodeFactory.TypeOf(type).Member("IsCollectible"));
        return Cs.If(
            Cs.Binary(CsOperator.AndAlso, room, live),
            Cs.Body(
                Cs.Statement(Cs.Assign(chain.Member(Sibling), self.Member(Spare))),
                Cs.Statement(Cs.Assign(self.Member(Spare), chain))));
    }
}
