using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// An enumerator SequenceEqual walks with is disposed behind the second one, as the reference's using statements nest.
internal static class HeldWalk
{
    private const string Walking = "walking";

    public static bool Releases(ChainShape shape) => shape.Plan.Terminal.Kind == TerminalKind.SequenceEqual;

    public static IEnumerable<CsStatement> Around(ChainShape shape, IEnumerable<CsStatement> body)
    {
        if (!Holds(shape.Plan))
        {
            return body;
        }

        var walking = Cs.Id(Walking);
        var held = Cs.Binary(CsOperator.NotEqual, walking, Cs.Literal(null));
        var released = Cs.If(held, Cs.Body(Cs.Statement(walking.Member("Dispose").Call())));
        return
        [
            Cs.Local(Cs.Type("global::System.IDisposable"), Walking, Cs.Literal(null)),
            Cs.Try(Cs.Body([.. body]), null, Cs.Body(released)),
        ];
    }

    // The walk itself: the outer finally has the enumerator until it is exhausted, then it is disposed where it ran.
    public static IEnumerable<CsStatement> Walked(CsExpression enumerator, IEnumerable<CsStatement> walk) =>
    [
        Cs.Statement(Cs.Assign(Cs.Id(Walking), enumerator)),
        .. walk,
        Cs.Statement(Cs.Assign(Cs.Id(Walking), Cs.Literal(null))),
        Cs.Statement(enumerator.Member("Dispose").Call()),
    ];

    private static bool Holds(ChainPlan plan) =>
        plan.Collection is { Walk: CollectionWalk.Interface }
        || plan.Collection is { Walk: CollectionWalk.Enumerator, IsExact: false }
        || plan.Stages.Any(stage => stage.OperandRoot == RootKind.Collection);
}
