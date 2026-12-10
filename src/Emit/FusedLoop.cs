using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class FusedLoop
{
    public const string Item = "item";

    public static string Stages(ChainShape shape, bool discardLast, List<CsStatement> body)
    {
        var current = Item;
        for (var stage = 0; stage < shape.Plan.Stages.Length; stage++)
        {
            var call = Cs.Id(shape.Local(stage)).Call(Cs.Id(current));
            if (shape.Plan.Stages[stage].Operator == OperatorKind.Where)
            {
                body.Add(Cs.Statement(call));
                body.Add(Cs.If(Cs.Unary(CsOperator.Not, call), Cs.Body(Cs.Continue())));
            }
            else if (discardLast && stage == shape.Plan.Stages.Length - 1)
            {
                body.Add(Cs.Statement(call));
            }
            else
            {
                current = "value" + stage;
                body.Add(Cs.Local(shape.Element(stage + 1), current, call));
            }
        }

        return current;
    }

    public static CsStatement Over(ChainShape shape, List<CsStatement> body) =>
        Cs.ForEach(shape.Element(0), Item, Cs.Id("array"), Cs.Body([.. body]));
}
