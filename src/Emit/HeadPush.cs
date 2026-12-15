using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class HeadPush
{
    private const string Sink = "sink";

    private static readonly Dictionary<TerminalEmission, Func<ChainShape, IEnumerable<CsStatement>>> Loops = new()
    {
        { TerminalEmission.LastFromEnd, FromEndTerminal.Pushed },
        { TerminalEmission.LastOrDefaultFromEnd, FromEndTerminal.Pushed },
        { TerminalEmission.LastAtEnd, AtEndTerminal.Pushed },
        { TerminalEmission.LastOrDefaultAtEnd, AtEndTerminal.Pushed },
        { TerminalEmission.ElementAtIndexed, ElementAtTerminal.Pushed },
        { TerminalEmission.ElementAtOrDefaultIndexed, ElementAtTerminal.Pushed },
        { TerminalEmission.ElementAtCounted, ElementAtTerminal.PushedOrScanned },
        { TerminalEmission.ElementAtOrDefaultCounted, ElementAtTerminal.PushedOrScanned },
    };

    public static TypeBuilder<FileBuilder> AddTo(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        var output = shape.SignatureText(shape.Stages);
        var length = shape.Plan.Root == RootKind.List ? "Count" : "Length";
        var source = NodeFactory.NullForgiving(NodeFactory.This().Member(ChainShape.SourceFieldName));
        type = type
            .Method(Cs.Type("void"), SourceInterfaces.Run).Public()
            .Parameter(SourceInterfaces.ConsumerOf(output), Sink)
            .Body([.. Run(shape)]).End()
            .Method(Cs.Type("int"), SourceInterfaces.Length).Public()
            .Body(Cs.Return(source.Member(length))).End()
            .Method(Cs.Type("void"), SourceInterfaces.Release).Public()
            .Body([.. Release(shape)]).End();
        return shape.Seeks ? SeekTo(type) : type;
    }

    private static TypeBuilder<FileBuilder> SeekTo(TypeBuilder<FileBuilder> type)
    {
        var stored = Cs.Assign(NodeFactory.This().Member(ChainShape.IndexFieldName), Cs.Id("index"));
        return type
            .Method(Cs.Type("void"), SourceInterfaces.Seek).Public().Parameter(Cs.Type("int"), "index")
            .Body(Cs.Statement(stored)).End();
    }

    private static IEnumerable<CsStatement> Release(ChainShape shape)
    {
        var chain = Cs.Id("chain");
        yield return Cs.Local(shape.Carrier, "chain", NodeFactory.This());
        foreach (var statement in CarrierRelease.Statements(shape, chain))
        {
            yield return statement;
        }
    }

    private static IEnumerable<CsStatement> Run(ChainShape shape)
    {
        foreach (var statement in Preamble(shape))
        {
            yield return statement;
        }

        var loop = shape.Emission is { } emission && Loops.TryGetValue(emission, out var scan)
            ? scan(shape)
            : PushLoop(shape);
        foreach (var statement in loop)
        {
            yield return statement;
        }
    }

    public static CsExpression Push(ChainShape shape, CsExpression value)
    {
        var pushed = shape.NeedsCast(shape.Stages - 1)
            ? NodeFactory.Cast(
                TypeText.Parse(shape.SignatureText(shape.Stages)),
                NodeFactory.Cast(Cs.Type("object"), value))
            : value;
        return Cs.Id(Sink).Member(SourceInterfaces.Accept).Call(pushed);
    }

    private static IEnumerable<CsStatement> Preamble(ChainShape shape)
    {
        var chain = Cs.Id("chain");
        yield return Cs.Local(shape.Carrier, "chain", NodeFactory.This());
        var source = NodeFactory.NullForgiving(chain.Member(ChainShape.SourceFieldName));
        yield return shape.IteratesSpan
            ? Cs.Var(ChainShape.ItemsName, ToListNames.Marshal("AsSpan").Call(source))
            : Cs.Local(shape.Root, ChainShape.ItemsName, source);
        for (var stage = 0; stage < shape.Stages; stage++)
        {
            var field = NodeFactory.NullForgiving(chain.Member(shape.Field(stage)));
            yield return Cs.Local(shape.Delegate(stage), shape.Local(stage), field);
        }

        foreach (var statement in CarrierRelease.Statements(shape, chain))
        {
            yield return statement;
        }
    }

    internal static IEnumerable<CsStatement> PushLoop(ChainShape shape)
    {
        var body = new List<CsStatement>();
        var last = FusedLoop.Stages(shape, false, body);
        var accept = Push(shape, Cs.Id(last));
        body.Add(shape.Stops ? Cs.If(Cs.Unary(CsOperator.Not, accept), Cs.Body(Cs.Return())) : Cs.Statement(accept));
        return FusedLoop.Over(shape, body);
    }
}
