using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class StageBuilder
{
    private const string Chain = "chain";

    public static TypeBuilder<FileBuilder> AddTo(TypeBuilder<FileBuilder> type, ChainShape shape, int stage)
    {
        var argument = shape.ArgumentName(stage);
        var method = type
            .Method(shape.Sequence(stage + 1), shape.Method(stage)).Public().Static()
            .Attribute(LocationAttribute.Usage(shape.Plan.Stages[stage].Location))
            .Parameter(shape.Sequence(stage), "source", "this")
            .Parameter(shape.Delegate(stage), argument);
        foreach (var parameter in shape.TypeParameters)
        {
            method = method.Generic(parameter.Name, [.. parameter.Constraints.Select(ConstraintText.Parse)]);
        }

        return method.Body([.. Statements(shape, stage, argument)]).End();
    }

    private static IEnumerable<CsStatement> Statements(ChainShape shape, int stage, string argument)
    {
        var chain = Cs.Id(Chain);
        if (stage == 0)
        {
            yield return NullCheck("source");
            yield return NullCheck(argument);
            yield return Cs.Local(shape.Carrier, Chain, Cs.Binary(CsOperator.Coalesce, shape.FreeSlot, NodeFactory.New(shape.Carrier)));
            yield return Cs.Statement(Cs.Assign(shape.FreeSlot, Cs.Literal(null)));
            yield return Cs.Statement(Cs.Assign(chain.Member(ChainShape.SourceFieldName), NodeFactory.Cast(shape.Root, Cs.Id("source"))));
        }
        else
        {
            yield return Cs.Local(shape.Carrier, Chain, NodeFactory.Cast(shape.Carrier, Cs.Id("source")));
            yield return ReleasingNullCheck(shape, chain, argument);
        }

        yield return Cs.Statement(Cs.Assign(chain.Member(shape.Field(stage)), Cs.Id(argument)));
        yield return Cs.Return(chain);
    }

    private static CsStatement ReleasingNullCheck(ChainShape shape, CsExpression chain, string name) =>
        Cs.If(
            Cs.Binary(CsOperator.Equal, Cs.Id(name), Cs.Literal(null)),
            Cs.Body([.. CarrierRelease.Statements(shape, chain), Cs.Throw(NodeFactory.New(Cs.Type("ArgumentNullException"), Cs.Literal(name)))]));

    private static CsStatement NullCheck(string name) =>
        Cs.Statement(Cs.Id("ArgumentNullException").Member("ThrowIfNull").Call(Cs.Id(name)));
}
