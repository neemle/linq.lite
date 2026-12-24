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

    public const string Up = "up";

    private const string Name = "Step";
    private const string LinkName = "StepLink";
    private const string Sibling = "Sibling";
    private const string Next = "Next";
    private const string Selector = "selector";
    private const string Predicate = "predicate";
    private const string Count = "count";
    private const string Fresh = "TNext";
    private const string Typed = "typed";
    private const int SpareLimit = 8;

    public static CsType Of(string element) => Cs.Generic(Name, TypeText.Parse(element));

    public static CsType Type(ChainShape shape) => Of(shape.SignatureText(shape.LevelStage + 1));

    public static IEnumerable<CsTypeDeclaration> Declarations(IReadOnlyList<ChainShape> carriers)
    {
        if (!carriers.Any(carrier => carrier.Steps))
        {
            yield break;
        }

        var linked = carriers[0].Linked;
        if (linked)
        {
            var link = Cs.Document(Emitter.Version).Class(LinkName).Modifier("file").Abstract();
            yield return (EndsEveryStep(carriers[^1]) ? link.Base(SteppedForm.EndType) : link)
                .Field(Cs.Nullable(Cs.Type(LinkName)), Sibling).Internal().End()
                .End().Build().Types[0];
        }

        var held = carriers
            .Where(carrier => carrier.Kind == LevelKind.Held)
            .Select(carrier => carrier.Plan.Stages[carrier.LevelStage].Operator)
            .Distinct()
            .Order();
        yield return Declaration(linked, [.. held], carriers[^1]);
        if (SteppedForm.EndsInItsStep(carriers[^1]))
        {
            yield return SteppedForm.StepDeclaration();
        }
    }

    private static bool EndsEveryStep(ChainShape last) => last is { Stepped: true, Pulled: true };

    public static TypeBuilder<FileBuilder> AddTo(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        type = type.Method(Cs.Type("void"), Release).Public().Override()
            .Body([.. CarrierRelease.Statements(shape, NodeFactory.This())]).End();
        if (shape.Next is { Kind: LevelKind.Held } held)
        {
            type = AddHeld(type, shape, held);
        }

        foreach (var stage in Counts(shape).Where(stage => stage > shape.LevelStage && stage < shape.Stages))
        {
            type = AddCount(type, shape, stage);
        }

        return shape.Next is { Kind: LevelKind.Select } next
            ? AddNext(type, shape, next)
            : shape.Linked ? AddLast(type, shape) : type;
    }

    public static IEnumerable<CsStatement> Link(ChainShape shape, int stage, string argument)
    {
        var up = Cs.Id(Up);
        var type = Of(shape.SignatureText(stage));
        foreach (var statement in Taken(shape, stage, argument, type))
        {
            yield return statement;
        }

        if (shape.IsDelegate(stage) || shape.IsSequence(stage))
        {
            yield return NullCheck(argument);
        }

        var op = shape.Plan.Stages[stage].Operator;
        var method = shape.Counted(stage) ? shape.Method(stage) : OperatorTraits.Maps(op) ? Next : op.ToString();
        yield return Cs.Return(up.Member(method).Call(Cs.Id(argument)));
    }

    public static IEnumerable<CsStatement> Taken(ChainShape shape, int stage, string argument, CsType type)
    {
        var source = Cs.Id(shape.SourceName(stage));
        if (shape.TakesReturned)
        {
            foreach (var statement in ForeignList.Carried(source, type, Up, StandDown.Returned(shape, stage)))
            {
                yield return statement;
            }
        }
        else if (!EmptyArray.Applies(shape))
        {
            yield return Cs.Local(type, Up, NodeFactory.Cast(type, source));
        }
        else
        {
            yield return Cs.Local(Cs.Nullable(type), Up, NodeFactory.As(type, source));
            yield return EmptyArray.Passed(shape, stage, argument, Cs.Id(Up));
        }
    }

    private static int[] Counts(ChainShape shape) =>
    [
        .. Enumerable.Range(0, shape.Plan.Stages.Length)
            .Where(stage => stage > shape.FirstSelect && shape.Counted(stage)),
    ];

    private static CsTypeDeclaration Declaration(bool linked, OperatorKind[] held, ChainShape shape)
    {
        var item = Cs.TypeParameter("T");
        var type = Cs.Document(Emitter.Version).Class(Name).Modifier("file").Abstract().Generic("T");
        type = linked ? type.Base(Cs.Type(LinkName)) : EndsEveryStep(shape) ? type.Base(SteppedForm.EndType) : type;
        type = type.Base(Cs.Generic("IEnumerable", item))
            .Method(Cs.Type("void"), Release).Public().Abstract().End();
        if (linked)
        {
            type = type.Method(Cs.Generic("IEnumerable", Cs.TypeParameter("U")), Next).Public().Abstract().Generic("U")
                .Parameter(TypeText.Parse("global::System.Func<T, U>"), Selector).End();
        }

        foreach (var op in held)
        {
            type = Unsupported(type, op.ToString(), HeldType(op), Predicate);
        }

        foreach (var stage in Counts(shape))
        {
            type = Unsupported(type, shape.Method(stage), shape.Delegate(stage), Count);
        }

        type = type.Add(CarrierBuilder.Enumerator(Cs.Generic("IEnumerator", item), Cs.Generic("IEnumerable", item)));
        return type.Add(CarrierBuilder.Enumerator(Cs.Type("IEnumerator"), Cs.Type("IEnumerable")))
            .End().Build().Types[0];
    }

    private static CsType HeldType(OperatorKind op) => op switch
    {
        OperatorKind.Append or OperatorKind.Prepend => Cs.TypeParameter("T"),
        OperatorKind.Concat => Cs.Generic("IEnumerable", Cs.TypeParameter("T")),
        _ => TypeText.Parse(FormSignatures.Link(op, "T", "bool")),
    };

    private static TypeBuilder<FileBuilder> Unsupported(
        TypeBuilder<FileBuilder> type,
        string method,
        CsType argument,
        string name) =>
        type.Method(Cs.Generic("IEnumerable", Cs.TypeParameter("T")), method).Public().Virtual()
            .Parameter(argument, name)
            .Body(Cs.Throw(NodeFactory.New(Cs.Type("NotSupportedException")))).End();

    private static TypeBuilder<FileBuilder> AddCount(TypeBuilder<FileBuilder> type, ChainShape shape, int stage)
    {
        var self = NodeFactory.This();
        return type.Method(shape.SignatureSequence(stage + 1), shape.Method(stage)).Public().Override()
            .Parameter(shape.Delegate(stage), Count)
            .Body(
            [
                .. StageBuilder.Admitted(shape, shape, stage, Count, self),
                .. StageBuilder.Stored(shape, shape, self, stage, Count),
                Cs.Return(self),
            ])
            .End();
    }

    private static TypeBuilder<FileBuilder> AddHeld(
        TypeBuilder<FileBuilder> type,
        ChainShape shape,
        ChainShape next)
    {
        var stage = next.LevelStage;
        var argument = shape.ArgumentName(stage);
        return type.Method(shape.SignatureSequence(stage + 1), shape.Plan.Stages[stage].Operator.ToString())
            .Public().Override()
            .Parameter(shape.SignatureArgument(stage), argument)
            .Body([.. Holding(next, stage, argument)]).End();
    }

    private static IEnumerable<CsStatement> Holding(ChainShape next, int stage, string argument)
    {
        var self = NodeFactory.This();
        var chain = Cs.Id("chain");
        yield return Cs.Local(Cs.Nullable(next.Carrier), "chain", self.Member(Spare));
        yield return Cs.If(
            Cs.Binary(CsOperator.Equal, chain, Cs.Literal(null)),
            Cs.Body(
                Cs.Statement(Cs.Assign(chain, NodeFactory.New(next.Carrier))),
                Cs.Statement(Cs.Assign(chain.Member(Previous), self)),
                Cs.Statement(Cs.Assign(self.Member(Spare), chain))));
        yield return StageBuilder.Store(next, chain, stage, argument);
        yield return Cs.Return(chain);
    }

    public static CsStatement NullCheck(string argument) =>
        ArgumentChecks.Rejected(argument, Cs.Statement(Cs.Id(Up).Member(Release).Call()));

    private static TypeBuilder<FileBuilder> AddLast(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        var function = TypeText.Parse("global::System.Func<" + shape.SignatureText(shape.LevelStage + 1) + ", U>");
        return type.Method(Cs.Generic("IEnumerable", Cs.TypeParameter("U")), Next).Public().Override().Generic("U")
            .Parameter(function, Selector)
            .Body(Cs.Throw(NodeFactory.New(Cs.Type("NotSupportedException")))).End();
    }

    private static TypeBuilder<FileBuilder> AddNext(TypeBuilder<FileBuilder> type, ChainShape shape, ChainShape next)
    {
        var stage = next.LevelStage;
        var output = next.SignatureText(stage + 1);
        var reused = shape.Parameters.Contains(output);
        var made = reused ? Fresh : output;
        var function = reused
            ? TypeText.Parse("global::System.Func<" + shape.SignatureText(stage) + ", " + Fresh + ">")
            : shape.SignatureDelegate(stage);
        return type.Method(Cs.Generic("IEnumerable", TypeText.Parse(made)), Next).Public().Override()
            .Generic(made)
            .Parameter(function, Selector)
            .Body([.. Making(next, stage, reused)]).End();
    }

    private static IEnumerable<CsStatement> Making(ChainShape next, int stage, bool reused)
    {
        var self = NodeFactory.This();
        var link = Cs.Id("link");
        var chain = Cs.Id("chain");
        var hops = Cs.Id("hops");
        var type = next.Carrier;
        yield return Cs.Local(Cs.Nullable(Cs.Type(LinkName)), "link", self.Member(Spare));
        yield return Cs.Local(Cs.Nullable(type), "chain", Cs.Literal(null));
        yield return Cs.Local(Cs.Type("int"), "hops", Cs.Literal(0));
        yield return Cs.While(
            Cs.Binary(CsOperator.NotEqual, link, Cs.Literal(null)),
            Cs.Body(
                Cs.Statement(Cs.Assign(chain, NodeFactory.As(type, link))),
                Cs.If(Cs.Binary(CsOperator.NotEqual, chain, Cs.Literal(null)), Cs.Body(Cs.Break())),
                Cs.Statement(Cs.Assign(link, link.Member(Sibling))),
                Cs.Statement(Arithmetic.Next(hops))));
        yield return Cs.If(
            Cs.Binary(CsOperator.Equal, chain, Cs.Literal(null)),
            Cs.Body(
                Cs.Statement(Cs.Assign(chain, NodeFactory.New(type))),
                Cs.Statement(Cs.Assign(chain.Member(Previous), self)),
                Cached(self, chain, hops, type)));
        foreach (var statement in Handed(next, stage, reused))
        {
            yield return statement;
        }
    }

    private static IEnumerable<CsStatement> Handed(ChainShape next, int stage, bool reused)
    {
        var chain = Cs.Id("chain");
        if (!reused)
        {
            yield return StageBuilder.Store(next, chain, stage, Selector);
            yield return Cs.Return(chain);
            yield break;
        }

        var type = next.Delegate(stage);
        yield return Cs.Local(type, Typed, NodeFactory.Cast(type, Boxed(Cs.Id(Selector))));
        yield return StageBuilder.Store(next, chain, stage, Typed);
        yield return Cs.Return(NodeFactory.Cast(Cs.Generic("IEnumerable", Cs.TypeParameter(Fresh)), Boxed(chain)));
    }

    private static CsExpression Boxed(CsExpression value) => NodeFactory.Cast(Cs.Type("object"), value);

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
