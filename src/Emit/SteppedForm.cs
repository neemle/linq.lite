using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Behind a Select at a generic site the carrier cannot name an accumulator of the caller's type parameters (LINQ-354).
// Stepped, the last carrier hands the elements out one at a time and the terminal stays in the interceptor.
internal static class SteppedForm
{
    private const string Interface = "IStepped";
    private const string Next = "Next";
    private const string Value = "value";
    private const string Stepped = "stepped";
    private const string Done = "done";

    private static readonly HashSet<(bool Layered, bool Closed)> Rows = [(true, false)];

    private static readonly Dictionary<TerminalEmission, Func<ChainShape, TerminalParts>> Terminals = new()
    {
        { TerminalEmission.FusedAggregateSeed, FoldTerminal.Parts },
        { TerminalEmission.FusedAggregateSelector, FoldTerminal.Parts },
    };

    public static bool Chosen(bool layered, bool closed) => Rows.Contains((layered, closed));

    public static CsType Type(ChainShape shape) => Cs.Generic(Interface, Element(shape));

    public static CsTypeDeclaration Declaration(ChainShape shape) =>
        Cs.Document(Emitter.Version).Interface(Interface).Modifier("file")
            .Generic(shape.SignatureText(shape.TerminalIndex))
            .Method(Cs.Type("bool"), Next).Parameter(Element(shape), Value, "out").End()
            .Method(Cs.Type("void"), StepClass.Release).End()
            .End().Build().Types[0];

    // A carrier of several objects overrides Release already (StepClass).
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

    // The interceptor: the null checks in signature order, then the terminal over one element at a time. Every exit
    // leaves the carrier home: the step that finds no element releases it, anything else that leaves does it here.
    public static IEnumerable<CsStatement> Statements(ChainShape shape, CsExpression source)
    {
        var type = Type(shape);
        var stepped = Cs.Id(Stepped);
        if (EmptyArray.Applies(shape))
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
        var done = Cs.Id(Done);
        var more = stepped.Member(Next).Call(NodeFactory.Out(Cs.Id(Value)));
        var loop = Cs.While(more, Cs.Body(parts.Element(Value)));
        var ended = Cs.Statement(Cs.Assign(done, Cs.Literal(true)));
        var left = Cs.If(Cs.Unary(CsOperator.Not, done), Cs.Body(release));
        return
        [
            .. parts.Before,
            Cs.Local(Cs.Type("bool"), Done, Cs.Literal(false)),
            Cs.Local(Element(shape), Value, NodeFactory.NullForgiving(NodeFactory.Default())),
            Cs.Try(Cs.Body(loop, ended), null, Cs.Body(left)),
            parts.After,
        ];
    }

    // The carrier side, free of the terminal: the stages in chain order until one element passes them all.
    private static IEnumerable<CsStatement> Stepping(ChainShape shape)
    {
        var chain = Cs.Id(TerminalBuilder.Chain);
        yield return Cs.Local(shape.Carrier, TerminalBuilder.Chain, NodeFactory.This());
        foreach (var statement in CarrierRelease.Walk(shape, chain, TerminalBuilder.LevelName))
        {
            yield return statement;
        }

        foreach (var statement in TerminalBuilder.Loaded(shape))
        {
            yield return statement;
        }

        var body = new List<CsStatement>();
        var current = FusedLoop.Stages(shape, false, body);
        body.Add(Cs.Statement(Cs.Assign(Cs.Id(Value), Cs.Id(current))));
        body.Add(Cs.Return(Cs.Literal(true)));
        foreach (var statement in SteppedCursor.Of(shape).Loop(shape, TerminalBuilder.Holder(shape, 1), body))
        {
            yield return statement;
        }

        yield return Cs.Statement(Cs.Id(StepClass.Release).Call());
        yield return Cs.Statement(Cs.Assign(Cs.Id(Value), NodeFactory.NullForgiving(NodeFactory.Default())));
        yield return Cs.Return(Cs.Literal(false));
    }

    private static CsType Element(ChainShape shape) => TypeText.Parse(shape.SignatureText(shape.TerminalIndex));
}
