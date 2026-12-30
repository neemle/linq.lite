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
        var searched = Searched(shape, stage);
        LoopScopes.Open(body, rest =>
        {
            CsStatement[] defaulted =
            [
                given,
                Cs.Local(element, current, Value(shape, stage)),
                .. rest,
            ];
            var tail = searched ?? Cs.While(Cs.Unary(CsOperator.Not, seen), Cs.Body(defaulted));
            return ([given, .. rest], [tail]);
        });
        return current;
    }

    // Contains over an empty source asks the sought value about the default, not the element about the value.
    private static CsStatement? Searched(ChainShape shape, int stage)
    {
        if (shape.Plan.Terminal.Kind != TerminalKind.Contains || stage != shape.Stages - 1)
        {
            return null;
        }

        var sought = Cs.Id(shape.Plan.Terminal.Arguments[0].Name);
        return Cs.If(
            Cs.Unary(CsOperator.Not, Cs.Id(Seen(stage))),
            Cs.Body(Cs.Return(Equal(shape, sought, Value(shape, stage)))));
    }

    public static CsExpression Equal(ChainShape shape, CsExpression first, CsExpression second) => NodeFactory
        .TypeReference(Cs.Generic(
            "global::System.Collections.Generic.EqualityComparer", shape.Element(shape.TerminalIndex)))
        .Member("Default").Member("Equals").Call(first, second);

    public IEnumerable<CsStatement> Finally(ChainShape shape, int stage) => [];

    public IEnumerable<ScratchUse> Scratch(ChainShape shape, int stage) => [];

    public static CsExpression Value(ChainShape shape, int stage) => shape.HasArgument(stage)
        ? Cs.Id(shape.Local(stage))
        : NodeFactory.NullForgiving(NodeFactory.Default());

    private static string Seen(int stage) => "seen" + stage;
}
