using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class FusedLoop
{
    public const string Item = "item";

    public static CsStatement Build(ChainShape shape)
    {
        var body = new List<CsStatement>();
        var current = Item;
        for (var stage = 0; stage < shape.Plan.Stages.Length; stage++)
        {
            var call = Cs.Id(shape.Local(stage)).Call(Cs.Id(current));
            if (shape.Plan.Stages[stage].Operator == OperatorKind.Where)
            {
                body.Add(Cs.If(Cs.Unary(CsOperator.Not, call), Cs.Body(Cs.Continue())));
            }
            else if (IsDiscarded(shape, stage))
            {
                body.Add(Cs.Statement(call));
            }
            else
            {
                current = "value" + stage;
                body.Add(Cs.Local(shape.Element(stage + 1), current, call));
            }
        }

        body.Add(Cs.Statement(Cs.Assign(Cs.Id(shape.Accumulator), NodeFactory.Checked(Cs.Binary(CsOperator.Add, Cs.Id(shape.Accumulator), Addend(shape, current))))));
        return Cs.ForEach(shape.Element(0), Item, Cs.Id("array"), Cs.Body([.. body]));
    }

    private static bool IsDiscarded(ChainShape shape, int stage) =>
        shape.Plan.Terminal.Kind == TerminalKind.Count && stage == shape.Plan.Stages.Length - 1;

    private static CsExpression Addend(ChainShape shape, string current) =>
        shape.Plan.Terminal.Kind == TerminalKind.Count ? Cs.Literal(1) : Cs.Id(current);
}
