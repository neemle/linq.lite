using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A question only the call can answer: whether a run of Skips skips nothing, or whether a Select gives a value type.
internal sealed record SizeOptTest(EquatableArray<int> Idle, int Typed = -1)
{
    public CsExpression Condition(ChainShape shape)
    {
        if (Typed >= 0)
        {
            return StandDown.IsValue(TypeText.Parse(shape.Plan.Stages[Typed].ResultElementType));
        }

        CsExpression? all = null;
        foreach (var link in Idle)
        {
            var one = Cs.Binary(CsOperator.LessThanOrEqual, Cs.Id(shape.Local(link)), Cs.Literal(0));
            all = all is null ? one : Cs.Binary(CsOperator.AndAlso, all, one);
        }

        return all!;
    }
}
