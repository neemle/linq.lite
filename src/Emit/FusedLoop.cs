using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class FusedLoop
{
    public const string Item = "item";

    public static string Stages(ChainShape shape, bool discardLast, List<CsStatement> body) =>
        Between(shape, 0..shape.Stages, Item, discardLast, body);

    public static string Between(
        ChainShape shape,
        Range stages,
        string start,
        bool discardLast,
        List<CsStatement> body)
    {
        var current = start;
        var end = stages.End.Value;
        for (var stage = stages.Start.Value; stage < end; stage++)
        {
            var call = Cs.Id(shape.Local(stage)).Call(Cs.Id(current));
            if (shape.Plan.Stages[stage].Operator == OperatorKind.Where)
            {
                body.Add(Cs.If(Cs.Unary(CsOperator.Not, call), Cs.Body(Cs.Continue())));
            }
            else if (discardLast && stage == end - 1)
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
        Cs.ForEach(shape.Element(0), Item, Cs.Id(ChainShape.ItemsName), Cs.Body([.. body]));
}
