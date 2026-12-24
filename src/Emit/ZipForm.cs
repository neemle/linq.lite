using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Zip moves a cursor of each further sequence, and holds each as ZipIterator's using declarations hold theirs.
internal sealed class ZipForm : IStageForm
{
    private const string Enumerator = "global::System.Collections.Generic.IEnumerator";

    private const string Tuple = "global::System.ValueTuple";

    public static readonly ZipForm Instance = new();

    private static readonly ConditionalWeakTable<CsStatement, CsStatement> Disposals = new();

    // The moves an array's element is read behind: ZipIterator reads it after the other cursors moved.
    private static readonly ConditionalWeakTable<CsStatement, object> Early = new();

    public StageKind Kind => StageKind.SecondCursor;

    public IEnumerable<CsStatement> Locals(ChainShape shape, int stage) => Operands(shape, stage).Select(
        (operand, at) => Held(shape, stage, operand, at));

    // A bare list gives its enumerator before the further sequences give theirs.
    public static bool LeadsList(ChainShape shape) => shape.Plan.Root == RootKind.List && Leads(shape);

    public static bool HoldsCursors(IReadOnlyList<CsStatement> locals) =>
        locals.Any(local => Disposals.TryGetValue(local, out _));

    // What throws behind a cursor, another cursor or a set of the second sequence, still disposes it.
    public static List<CsStatement> Disposed(IReadOnlyList<CsStatement> locals, List<CsStatement> walk)
    {
        for (var at = locals.Count - 1; at >= 0; at--)
        {
            walk = Disposals.TryGetValue(locals[at], out var dispose)
                ? [locals[at], Cs.Try(Cs.Body([.. walk]), null, Cs.Body(dispose))]
                : [locals[at], .. walk];
        }

        return walk;
    }

    public static CsStatement[] Read(CsStatement read, IReadOnlyList<CsStatement> body)
    {
        var early = body.TakeWhile(statement => Early.TryGetValue(statement, out _)).Count();
        return [.. body.Take(early), .. ReadOnce.Into(read, [.. body.Skip(early)])];
    }

    public string Step(ChainShape shape, int stage, string current, bool discard, List<CsStatement> body)
    {
        var operands = Operands(shape, stage).Count;
        for (var at = 0; at < operands; at++)
        {
            var moved = Cs.Id(Cursor(stage, at)).Member("MoveNext").Call();
            var ended = Cs.If(Cs.Unary(CsOperator.Not, moved), Cs.Body([.. StageForms.LeaveWalk(shape, stage)]));
            if (stage == 0 && shape.Plan.Root == RootKind.Array && shape.Upstream is null)
            {
                Early.Add(ended, ended);
            }

            body.Add(ended);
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

    public IEnumerable<ScratchUse> Scratch(ChainShape shape, int stage) => [];

    private static bool Leads(ChainShape shape) => shape.Upstream is null && shape.Plan.Stages.Length > 0
        && shape.Plan.Stages[0].Operator is OperatorKind.Zip or OperatorKind.ZipSelector or OperatorKind.Zip3;

    private static CsStatement Held(ChainShape shape, int stage, string operand, int at)
    {
        var type = Cs.Generic(Enumerator, TypeText.Parse(shape.Plan.Stages[stage].TypeArguments[at + 1]));
        var held = Cs.Local(type, Cursor(stage, at), Cs.Id(operand).Member("GetEnumerator").Call());
        Disposals.Add(held, Cs.Statement(Cs.Id(Cursor(stage, at)).Member("Dispose").Call()));
        return held;
    }

    private static List<string> Operands(ChainShape shape, int stage) => shape.Plan.Stages[stage].Operator
        == OperatorKind.Zip3
            ? [shape.Local(stage), shape.RestLocal(stage, 0)]
            : [shape.Local(stage)];

    private static string Cursor(int stage, int at) => "cursor" + stage + "_" + at;
}
