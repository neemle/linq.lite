using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Where the walk itself answers: after a source that gave nothing, the rest of the body runs once for the default.
internal sealed class DefaultIfEmptyForm : IStageForm
{
    public static readonly DefaultIfEmptyForm Instance = new();

    public StageKind Kind => StageKind.Inline;

    public IEnumerable<CsStatement> Locals(ChainShape shape, int stage) =>
        [Cs.Local(Cs.Type("bool"), Seen(stage), Cs.Literal(false))];

    public string Step(ChainShape shape, int stage, string current, bool discard, List<CsStatement> body)
    {
        var seen = Cs.Id(Seen(stage));
        var given = Cs.Statement(Cs.Assign(seen, Cs.Literal(true)));
        var element = shape.Element(stage + 1);
        LoopScopes.Open(body, rest =>
        {
            CsStatement[] defaulted =
            [
                given,
                Cs.Local(element, current, Value(shape, stage)),
                .. rest,
            ];
            var tail = Cs.While(Cs.Unary(CsOperator.Not, seen), Cs.Body(defaulted));
            return ([given, .. rest], [tail]);
        });
        return current;
    }

    public IEnumerable<CsStatement> Finally(ChainShape shape, int stage) => [];

    public IEnumerable<ScratchUse> Scratch(ChainShape shape, int stage) => [];

    public static CsExpression Value(ChainShape shape, int stage) => shape.HasArgument(stage)
        ? Cs.Id(shape.Local(stage))
        : NodeFactory.NullForgiving(NodeFactory.Default());

    private static string Seen(int stage) => "seen" + stage;
}
