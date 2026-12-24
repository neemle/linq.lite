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
        var pair = Cs.Generic(
            "global::System.ValueTuple", Cs.Type("int"), TypeText.Parse(shape.Plan.Stages[stage].TypeArguments[0]));
        var made = NodeFactory.New(pair, position, Cs.Id(current));
        body.Add(Cs.Local(shape.Element(stage + 1), value, made));
        return value;
    }

    public IEnumerable<CsStatement> Finally(ChainShape shape, int stage) => [];

    public IEnumerable<ScratchUse> Scratch(ChainShape shape, int stage) => [];

    private static string Position(int stage) => "position" + stage;
}
