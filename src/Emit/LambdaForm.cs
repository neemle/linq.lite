using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Where and Select, with and without the position of the element.
internal sealed class LambdaForm : IStageForm
{
    private const string Index = "index";

    public static readonly LambdaForm Instance = new();

    public StageKind Kind => StageKind.Inline;

    public IEnumerable<CsStatement> Locals(ChainShape shape, int stage) =>
        OperatorTraits.Indexed(shape.Plan.Stages[stage].Operator)
            ? [Cs.Local(Cs.Type("int"), Index + stage, Cs.Literal(-1))]
            : [];

    public string Step(ChainShape shape, int stage, string current, bool discard, List<CsStatement> body) =>
        FusedLoop.Linked(shape, stage, current, discard, body);

    public IEnumerable<CsStatement> Finally(ChainShape shape, int stage) => [];

    public IEnumerable<ScratchUse> Scratch(ChainShape shape, int stage) => [];
}
