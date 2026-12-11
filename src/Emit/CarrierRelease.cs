using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class CarrierRelease
{
    public static IEnumerable<CsStatement> Statements(ChainShape shape, CsExpression chain)
    {
        yield return Cs.Statement(Cs.Assign(chain.Member(ChainShape.SourceFieldName), Cs.Literal(null)));
        for (var stage = 0; stage < shape.Plan.Stages.Length; stage++)
        {
            yield return Cs.Statement(Cs.Assign(chain.Member(shape.Field(stage)), Cs.Literal(null)));
        }

        yield return Cs.Statement(Cs.Assign(shape.FreeSlot, chain));
    }
}
