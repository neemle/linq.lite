using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Zip moves a cursor of each further sequence, and holds each as ZipIterator's using declarations hold theirs.
internal sealed class ZipForm : IStageForm
{
    private const string Tuple = "global::System.ValueTuple";

    public static readonly ZipForm Instance = new();

    private static readonly ConditionalWeakTable<CsStatement, CsStatement> Disposals = new();

    private static readonly ConditionalWeakTable<CsStatement, object> Early = new();

    public StageKind Kind => StageKind.SecondCursor;

    public IEnumerable<CsStatement> Locals(ChainShape shape, int stage) => Operands(shape, stage).SelectMany(
        (operand, at) => Held(shape, stage, operand, at));

    public static bool LeadsList(ChainShape shape) => shape.Plan.Root == RootKind.List && Leads(shape);

    public static CsStatement[] Led(ChainShape shape, CsStatement[] walk)
    {
        var count = Cs.Id(shape.ListName).Member("Count");
        var filled = Cs.Binary(CsOperator.NotEqual, count, Cs.Literal(0));
        return
        [
            walk[0],
            Cs.Local(Cs.Type("bool"), "led", filled),
            Cs.If(Cs.Id("led"), Cs.Body(walk[1])),
            .. walk.Skip(2),
        ];
    }

    public static bool HoldsCursors(IReadOnlyList<CsStatement> locals) =>
        locals.Any(local => Disposals.TryGetValue(local, out _));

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
            var moved = Cursor(shape, stage, at).More();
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
            .. Enumerable.Range(0, operands).Select(at => Cursor(shape, stage, at).Current()),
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

    private static IReadOnlyList<CsStatement> Held(ChainShape shape, int stage, string operand, int at)
    {
        var cursor = Cursor(shape, stage, at);
        var held = cursor.Opened(Cs.Id(operand));
        Disposals.Add(held[^1], cursor.Disposal());
        return held;
    }

    private static List<string> Operands(ChainShape shape, int stage) => shape.Plan.Stages[stage].Operator
        == OperatorKind.Zip3
            ? [shape.Local(stage), shape.RestLocal(stage, 0)]
            : [shape.Local(stage)];

    private static ElementCursor Cursor(ChainShape shape, int stage, int at) => new(
        "cursor" + stage + "_" + at, shape.Plan.Stages[stage].TypeArguments[at + 1]);
}
