using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The interceptor of TakeLast or SkipLast makes System.Linq's range of its count; as a first link SkipLast of none is System.Linq's.
internal static class FromEndLink
{
    public const string Count = "count";

    private const string Range = "global::System.Range";

    private const string Index = "global::System.Index";

    public static IEnumerable<CsStatement> Statements(ChainShape shape, int stage)
    {
        if (shape.Plan.Stages[stage].Origin is not { } origin)
        {
            yield break;
        }

        var count = Cs.Id(Count);
        var taking = origin == OperatorKind.TakeLast;
        if (!taking && stage == 0)
        {
            var none = Cs.Binary(CsOperator.LessThanOrEqual, count, Cs.Literal(0));
            yield return Cs.If(none, Cs.Body(StandDown.Returned(shape, stage)));
        }

        var positive = Cs.Binary(CsOperator.GreaterThan, count, Cs.Literal(0));
        var guarded = taking || stage > 0;
        CsExpression taken = guarded ? NodeFactory.Conditional(positive, count, Cs.Literal(0)) : count;
        var fromEnd = NodeFactory.TypeReference(Cs.Type(Index)).Member("FromEnd").Call(taken);
        var made = NodeFactory.TypeReference(Cs.Type(Range)).Member(taking ? "StartAt" : "EndAt").Call(fromEnd);
        yield return Cs.Local(Cs.Type(Range), shape.ArgumentName(stage), made);
    }
}
