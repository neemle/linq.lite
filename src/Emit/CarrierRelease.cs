using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class CarrierRelease
{
    public static IEnumerable<CsStatement> Statements(ChainShape shape, CsExpression chain)
    {
        foreach (var statement in Fields(shape, chain))
        {
            yield return statement;
        }

        if (shape.Level == 1)
        {
            yield return Cs.Statement(Cs.Assign(shape.FreeSlot, chain));
            yield break;
        }

        var previous = NodeFactory.NullForgiving(chain.Member(StepClass.Previous));
        yield return Cs.Statement(previous.Member(StepClass.Release).Call());
    }

    public static IEnumerable<CsStatement> Flatten(ChainShape shape, Func<int, CsExpression> holder)
    {
        foreach (var carrier in shape.Carriers.Reverse())
        {
            foreach (var statement in Fields(carrier, holder(carrier.Level)))
            {
                yield return statement;
            }
        }

        yield return Cs.Statement(Cs.Assign(shape.RootLevel.FreeSlot, holder(1)));
    }

    private static IEnumerable<CsStatement> Fields(ChainShape shape, CsExpression chain)
    {
        if (shape.Level == 1)
        {
            yield return Cs.Statement(Cs.Assign(chain.Member(ChainShape.SourceFieldName), Cs.Literal(null)));
        }

        for (var stage = shape.FirstStage; stage < shape.Stages; stage++)
        {
            yield return Cs.Statement(Cs.Assign(chain.Member(shape.Field(stage)), Cs.Literal(null)));
        }
    }
}
