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
        foreach (var parameter in shape.TypeParameters)
        {
            method = method.Generic(parameter.Name, [.. parameter.Constraints.Select(ConstraintText.Parse)]);
        }

        return method.Body([.. Statements(shape)]).End();
    }

    private static IEnumerable<CsStatement> Statements(ChainShape shape)
    {
        var chain = Cs.Id(Chain);
        yield return Cs.Local(shape.Carrier, Chain, NodeFactory.Cast(shape.Carrier, Cs.Id("source")));
        yield return Cs.Local(shape.Root, "array", NodeFactory.NullForgiving(chain.Member(ChainShape.SourceFieldName)));
        for (var stage = 0; stage < shape.Plan.Stages.Length; stage++)
        {
            yield return Cs.Local(shape.Delegate(stage), shape.Local(stage), NodeFactory.NullForgiving(chain.Member(shape.Field(stage))));
        }

        yield return Cs.Statement(Cs.Assign(chain.Member(ChainShape.SourceFieldName), Cs.Literal(null)));
        for (var stage = 0; stage < shape.Plan.Stages.Length; stage++)
        {
            yield return Cs.Statement(Cs.Assign(chain.Member(shape.Field(stage)), Cs.Literal(null)));
        }

        yield return Cs.Statement(Cs.Assign(shape.FreeSlot, chain));
        yield return Cs.If(Cs.Binary(CsOperator.GreaterThan, Cs.Id("array").Member("Length"), Cs.Literal(50)), Cs.Body(Cs.Statement(Cs.Id("System").Member("Threading").Member("Thread").Member("Yield").Call())));
        var body = shape.Plan.Terminal.Kind == TerminalKind.ToList ? ToListTerminal.Statements(shape) : AccumulatingTerminal.Statements(shape);
        foreach (var statement in body)
        {
            yield return statement;
        }
    }
}
