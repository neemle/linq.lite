using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The one Append, Prepend or Concat over a bare root: what is known of its two parts, and the calls made on them.
internal static class Wrapping
{
    public const int Link = 0;

    private const int CheckedCountMajor = 11;

    private const string Generic = "global::System.Collections.Generic.";

    public static bool Concatenates(ChainShape shape) => shape.IsSequence(Link);

    public static bool Appends(ChainShape shape) => shape.Plan.Stages[Link].Operator == OperatorKind.Append;

    public static CsExpression Other(ChainShape shape) => Cs.Id(shape.Local(Link));

    public static CsType Element(ChainShape shape) => shape.Element(0);

    public static CsExpression Root(ChainShape shape) =>
        NodeFactory.Cast(Of("IEnumerable", shape), Cs.Id(ChainShape.ItemsName));

    public static CsExpression Operand(ChainShape shape) => NodeFactory.Cast(Of("IEnumerable", shape), Other(shape));

    public static bool IsText(ChainPlan plan) => plan.Stages[Link].OperandShape == OperandShape.Text;

    public static CsExpression Text(ChainShape shape) => NodeFactory.Cast(Cs.Type("string"), Other(shape));

    public static CsType Of(string name, ChainShape shape) => Cs.Generic(Generic + name, Element(shape));

    public static CsExpression Linq(ChainShape shape, string method, params CsExpression[] arguments)
    {
        var target = ForeignList.Linq(method) with { TypeArguments = new Values<CsType>([Element(shape)]) };
        return target.Call(arguments);
    }

    public static bool Collected(ChainPlan plan) =>
        plan.Root != RootKind.Collection || plan.Collection!.HoldsCount;

    public static bool Sized(ChainPlan plan) =>
        !Collected(plan)
        && plan.Collection is { IsExact: true, Walk: CollectionWalk.Enumerator or CollectionWalk.Index };

    public static bool OperandCollected(ChainPlan plan) =>
        plan.Stages[Link].OperandRoot is RootKind.Array or RootKind.List;

    public static bool OperandSearchable(ChainPlan plan) =>
        OperandCollected(plan) || plan.Stages[Link].OperandShape != OperandShape.Open;

    public static bool Checks(ChainShape shape) => shape.Plan.Terminal.LinqMajor >= CheckedCountMajor;

    public static CsExpression One(ChainShape shape, CsExpression length)
    {
        var sum = Cs.Binary(CsOperator.Add, length, Cs.Literal(1));
        return Checks(shape) ? NodeFactory.Checked(sum) : NodeFactory.Unchecked(sum);
    }

    public static IEnumerable<CsStatement> Called(ChainShape shape, TerminalExit exit) =>
        Concatenates(shape) ? ConcatCalls.Statements(shape) : ItemCalls.Statements(shape);

    public static bool Buffers(ChainShape shape) => shape.Plan.Terminal.Kind == TerminalKind.ToArray
        && (Concatenates(shape) ? ConcatArray.Buffers(shape.Plan) : ItemArray.Buffers(shape.Plan));
}
