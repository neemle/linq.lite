using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// An accumulator of the caller's type parameters: the carrier hands the interceptor one element (LINQ-354).
internal static class SteppedForm
{
    private const string Interface = "IStepped";
    public const string Next = "Next";
    private const string Value = "value";
    private const string Stepped = "stepped";
    private const string Index = "_index";

    private static readonly HashSet<(bool Layered, bool Closed)> Rows = [(true, false)];

    private static readonly Dictionary<TerminalEmission, Func<ChainShape, TerminalParts>> Terminals = new()
    {
        { TerminalEmission.FusedAggregateSeed, FoldTerminal.Parts },
        { TerminalEmission.FusedAggregateSelector, FoldTerminal.Parts },
    };

    public static bool Chosen(bool layered, bool closed) => Rows.Contains((layered, closed));

    public static CsType Of(CsType element) => Cs.Generic(Interface, element);

    public static CsType Type(ChainShape shape) => Of(Element(shape));

    public static CsExpression Counter(int stage) => Cs.Id(TerminalBuilder.Chain).Member(Index + stage);

    public static TypeBuilder<FileBuilder> Fields(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        type = SteppedCursor.All(shape).Aggregate(type, (fields, cursor) => cursor.Fields(fields, shape));
        foreach (var stage in Counted(shape))
        {
            type = type.Field(Cs.Type("int"), Index + stage).Internal().Initialize(Cs.Literal(-1)).End();
        }

        return SteppedParts.Fields(type, shape);
    }

    public static IEnumerable<CsStatement> Cleared(ChainShape shape, CsExpression chain) =>
    [
        .. SteppedCursor.All(shape).SelectMany(cursor => cursor.Cleared(chain)),
        .. Counted(shape).Select(stage => Cs.Statement(Cs.Assign(chain.Member(Index + stage), Cs.Literal(-1)))),
        .. SteppedParts.Cleared(shape, chain),
    ];

    private static IEnumerable<int> Counted(ChainShape shape) => Enumerable.Range(0, shape.Plan.Stages.Length)
        .Where(stage => OperatorTraits.Indexed(shape.Plan.Stages[stage].Operator));

    public static CsTypeDeclaration Declaration(ChainShape shape) =>
        Cs.Document(Emitter.Version).Interface(Interface).Modifier("file")
            .Generic(shape.SignatureText(shape.TerminalIndex))
            .Method(Cs.Type("bool"), Next).Parameter(Element(shape), Value, "out").End()
            .Method(Cs.Type("void"), StepClass.Release).End()
            .End().Build().Types[0];

    public static TypeBuilder<FileBuilder> AddTo(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        if (!shape.Steps)
        {
            type = type.Method(Cs.Type("void"), StepClass.Release).Public()
                .Body([.. CarrierRelease.Statements(shape, NodeFactory.This())]).End();
        }

        return type.Method(Cs.Type("bool"), Next).Public()
            .Parameter(Element(shape), Value, "out")
            .Body([.. Stepping(shape)]).End();
    }

    public static IEnumerable<CsStatement> Statements(ChainShape shape, CsExpression source)
    {
        var type = Type(shape);
        var stepped = Cs.Id(Stepped);
        if (shape.TakesReturned)
        {
            foreach (var statement in ForeignList.Carried(source, type, Stepped, StandDown.Returned(shape)))
            {
                yield return statement;
            }
        }
        else if (EmptyArray.Applies(shape))
        {
            yield return Cs.Local(Cs.Nullable(type), Stepped, NodeFactory.As(type, source));
            yield return EmptyArray.Terminal(shape, stepped);
        }
        else
        {
            yield return Cs.Local(type, Stepped, NodeFactory.Cast(type, source));
        }

        var release = Cs.Statement(stepped.Member(StepClass.Release).Call());
        foreach (var argument in shape.CheckedArguments)
        {
            var missing = Cs.Binary(CsOperator.Equal, Cs.Id(argument.Name), Cs.Literal(null));
            yield return Cs.If(missing, Cs.Body(release, ArgumentChecks.Throw(argument.Name)));
        }

        foreach (var statement in Looped(shape, stepped, release))
        {
            yield return statement;
        }
    }

    private static CsStatement[] Looped(ChainShape shape, CsExpression stepped, CsStatement release)
    {
        var parts = Terminals[shape.Emission!.Value](shape);
        var value = NodeFactory.Out(NodeFactory.Declaration(Element(shape), Value));
        var loop = Cs.While(stepped.Member(Next).Call(value), Cs.Body(parts.Element(Value)));
        return [.. parts.Before, Cs.Try(Cs.Body(loop), null, Cs.Body(release)), parts.After];
    }

    private static IEnumerable<CsStatement> Stepping(ChainShape shape)
    {
        var chain = Cs.Id(TerminalBuilder.Chain);
        yield return Cs.Local(shape.Carrier, TerminalBuilder.Chain, NodeFactory.This());
        foreach (var statement in CarrierRelease.Walk(shape, chain, TerminalBuilder.LevelName))
        {
            yield return statement;
        }

        CsExpression Holder(int level) => TerminalBuilder.Holder(shape, level);
        foreach (var statement in TerminalBuilder.Loaded(shape).Concat(CountState.Loaded(shape, Holder)))
        {
            yield return statement;
        }

        yield return DeadSkip.Source(
            shape, NodeFactory.NullForgiving(Holder(1).Member(ChainShape.SourceFieldName)));
        foreach (var statement in DeadSkip.Choosing(shape, Walked))
        {
            yield return statement;
        }

        yield return Cs.Statement(Cs.Assign(Cs.Id(Value), NodeFactory.NullForgiving(NodeFactory.Default())));
        yield return Cs.Return(Cs.Literal(false));
    }

    private static CsStatement[] Walked(ChainShape shape)
    {
        var body = new List<CsStatement>();
        var current = FusedLoop.Stages(shape, false, body);
        body.AddRange(Handed(current));
        var root = SteppedCursor.Of(shape).Loop(shape, SkipTakeLoop.Left(shape), body);
        return [.. SkipTakeLoop.Passing(shape), .. shape.Wraps ? SteppedParts.Over(shape, root) : root];
    }

    public static CsStatement[] Handed(string value) =>
        [Cs.Statement(Cs.Assign(Cs.Id(Value), Cs.Id(value))), Cs.Return(Cs.Literal(true))];

    private static CsType Element(ChainShape shape) => TypeText.Parse(shape.SignatureText(shape.TerminalIndex));
}
