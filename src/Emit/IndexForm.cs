using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Index gives each element with its position, counted with overflow checking as System.Linq counts it.
internal sealed class IndexForm : IStageForm
{
    public static readonly IndexForm Instance = new();

    public StageKind Kind => StageKind.Inline;

    public IEnumerable<CsStatement> Locals(ChainShape shape, int stage) =>
        [Cs.Local(Cs.Type("int"), Position(stage), Cs.Literal(-1))];

    public string Step(ChainShape shape, int stage, string current, bool discard, List<CsStatement> body)
    {
        var position = Cs.Id(Position(stage));
        var next = NodeFactory.Checked(Cs.Binary(CsOperator.Add, position, Cs.Literal(1)));
        body.Add(Cs.Statement(Cs.Assign(position, next)));
        if (discard)
        {
            return current;
        }

        var value = "value" + stage;
        body.Add(Cs.Local(shape.Element(stage + 1), value, Pair(shape, stage, position, Cs.Id(current))));
        return value;
    }

    public static CsExpression Pair(ChainShape shape, int stage, CsExpression position, CsExpression item)
    {
        var pair = Cs.Generic(
            "global::System.ValueTuple", Cs.Type("int"), TypeText.Parse(shape.Plan.Stages[stage].TypeArguments[0]));
        return NodeFactory.New(pair, position, item);
    }

    public IEnumerable<ScratchUse> Scratch(ChainShape shape, int stage) => [];

    private static string Position(int stage) => "position" + stage;
}
