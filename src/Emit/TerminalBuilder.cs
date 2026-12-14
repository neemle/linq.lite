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
        foreach (var argument in terminal.Arguments)
        {
            method = method.Parameter(TypeText.Parse(argument.TypeText), argument.Name);
        }

        foreach (var parameter in shape.TerminalParameters)
        {
            method = method.Generic(parameter);
        }

        var source = Cs.Id("source");
        var through = NodeFactory.Cast(TerminalInterface.Type(shape), source).Member(TerminalInterface.Method(shape));
        var body = shape.ThroughInterface
            ? [Cs.Return(through.Call([.. terminal.Arguments.Select(argument => Cs.Id(argument.Name))]))]
            : Statements(shape, NodeFactory.Cast(shape.Carrier, source));
        return method.Body([.. body]).End();
    }

    public static TypeBuilder<FileBuilder> AddInstanceTo(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        var result = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var method = type.Method(result, TerminalInterface.Method(shape)).Public();
        foreach (var argument in shape.Plan.Terminal.Arguments)
        {
            method = method.Parameter(TypeText.Parse(argument.TypeText), argument.Name);
        }

        return method.Body([.. Statements(shape, NodeFactory.This())]).End();
    }

    private static IEnumerable<CsStatement> Statements(ChainShape shape, CsExpression carrier)
    {
        var chain = Cs.Id(Chain);
        yield return Cs.Local(shape.Carrier, Chain, carrier);
        foreach (var argument in shape.Plan.Terminal.Arguments)
        {
            yield return ArgumentChecks.Releasing(shape, chain, argument.Name);
        }

        var source = NodeFactory.NullForgiving(chain.Member(ChainShape.SourceFieldName));
        yield return shape.IteratesSpan
            ? Cs.Var(ChainShape.ItemsName, ToListNames.Marshal("AsSpan").Call(source))
            : Cs.Local(shape.Root, ChainShape.ItemsName, source);
        foreach (var stage in shape.LoadedStages)
        {
            yield return Cs.Local(shape.Delegate(stage), shape.Local(stage), NodeFactory.NullForgiving(chain.Member(shape.Field(stage))));
        }

        foreach (var statement in CarrierRelease.Statements(shape, chain))
        {
            yield return statement;
        }

        foreach (var statement in Body(shape))
        {
            yield return statement;
        }
    }

    private static IEnumerable<CsStatement> Body(ChainShape shape) => shape.Plan.Terminal.Kind switch
    {
        TerminalKind.ToList => ToListTerminal.Statements(shape),
        TerminalKind.CountPredicate or TerminalKind.AnyPredicate or TerminalKind.AllPredicate =>
            PredicateTerminal.Statements(shape),
        TerminalKind.Any or TerminalKind.First or TerminalKind.FirstOrDefault => shape.CheapLength
            ? CheapLengthTerminal.Statements(shape)
            : EarlyExitTerminal.Statements(shape),
        _ => AccumulatingTerminal.Statements(shape),
    };
}
