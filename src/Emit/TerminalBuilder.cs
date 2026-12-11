using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class TerminalBuilder
{
    private const string Chain = "chain";

    public static TypeBuilder<FileBuilder> AddTo(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        var terminal = shape.Plan.Terminal;
        var method = type
            .Method(TypeText.Parse(terminal.ResultType), shape.TerminalMethod).Public().Static()
            .Attribute(LocationAttribute.Usage(terminal.Location))
            .Parameter(shape.Sequence(shape.TerminalIndex), "source", "this");
        foreach (var parameter in shape.TerminalParameters)
        {
            method = method.Generic(parameter);
        }

        var source = Cs.Id("source");
        var through = NodeFactory.Cast(TerminalInterface.Type(shape), source).Member(TerminalInterface.Method(shape));
        var body = shape.ThroughInterface
            ? [Cs.Return(through.Call())]
            : Statements(shape, NodeFactory.Cast(shape.Carrier, source));
        return method.Body([.. body]).End();
    }

    public static TypeBuilder<FileBuilder> AddInstanceTo(TypeBuilder<FileBuilder> type, ChainShape shape) =>
        type
            .Method(TypeText.Parse(shape.Plan.Terminal.ResultType), TerminalInterface.Method(shape)).Public()
            .Body([.. Statements(shape, NodeFactory.This())])
            .End();

    private static IEnumerable<CsStatement> Statements(ChainShape shape, CsExpression carrier)
    {
        var chain = Cs.Id(Chain);
        yield return Cs.Local(shape.Carrier, Chain, carrier);
        var source = NodeFactory.NullForgiving(chain.Member(ChainShape.SourceFieldName));
        yield return shape.IteratesSpan
            ? Cs.Var(ChainShape.ItemsName, ToListNames.Marshal("AsSpan").Call(source))
            : Cs.Local(shape.Root, ChainShape.ItemsName, source);
        for (var stage = 0; stage < shape.Plan.Stages.Length; stage++)
        {
            yield return Cs.Local(shape.Delegate(stage), shape.Local(stage), NodeFactory.NullForgiving(chain.Member(shape.Field(stage))));
        }

        foreach (var statement in CarrierRelease.Statements(shape, chain))
        {
            yield return statement;
        }

        var body = shape.Plan.Terminal.Kind == TerminalKind.ToList ? ToListTerminal.Statements(shape) : AccumulatingTerminal.Statements(shape);
        foreach (var statement in body)
        {
            yield return statement;
        }
    }
}
