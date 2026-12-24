using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Zip moves a cursor of each further sequence after the source gave its element, and disposes them last first.
internal sealed class ZipForm : IStageForm
{
    private const string Enumerator = "global::System.Collections.Generic.IEnumerator";

    private const string Tuple = "global::System.ValueTuple";

    public static readonly ZipForm Instance = new();

    public StageKind Kind => StageKind.SecondCursor;

    public IEnumerable<CsStatement> Locals(ChainShape shape, int stage) => Operands(shape, stage).Select(
        (operand, at) => Cs.Local(
            Cs.Generic(Enumerator, TypeText.Parse(shape.Plan.Stages[stage].TypeArguments[at + 1])),
            Cursor(stage, at),
            Cs.Id(operand).Member("GetEnumerator").Call()));

    public string Step(ChainShape shape, int stage, string current, bool discard, List<CsStatement> body)
    {
        var operands = Operands(shape, stage).Count;
        for (var at = 0; at < operands; at++)
        {
            var moved = Cs.Id(Cursor(stage, at)).Member("MoveNext").Call();
            body.Add(Cs.If(Cs.Unary(CsOperator.Not, moved), Cs.Body([.. StageForms.LeaveWalk(shape, stage)])));
        }

        CsExpression[] given =
        [
            Cs.Id(current),
            .. Enumerable.Range(0, operands).Select(at => Cs.Id(Cursor(stage, at)).Member("Current")),
        ];
        var link = shape.Plan.Stages[stage];
        var made = link.Operator == OperatorKind.ZipSelector
            ? Cs.Id(shape.RestLocal(stage, 0)).Call(given)
            : NodeFactory.New(
                Cs.Generic(Tuple, [.. link.TypeArguments.Take(given.Length).Select(TypeText.Parse)]), given);
        var value = "value" + stage;
        body.Add(Cs.Local(shape.Element(stage + 1), value, made));
        return value;
    }

    public IEnumerable<CsStatement> Finally(ChainShape shape, int stage) => Enumerable
        .Range(0, Operands(shape, stage).Count)
        .Reverse()
        .Select(at => Cs.Statement(Cs.Id(Cursor(stage, at)).Member("Dispose").Call()));

    public IEnumerable<ScratchUse> Scratch(ChainShape shape, int stage) => [];

    private static List<string> Operands(ChainShape shape, int stage) => shape.Plan.Stages[stage].Operator
        == OperatorKind.Zip3
            ? [shape.Local(stage), shape.RestLocal(stage, 0)]
            : [shape.Local(stage)];

    private static string Cursor(int stage, int at) => "cursor" + stage + "_" + at;
}
