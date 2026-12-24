using System.Collections.Generic;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The counts and the wrappers add nothing to the body but the ring of a range from the end.
internal sealed class PassedForm : IStageForm
{
    public static readonly PassedForm Instance = new();

    public StageKind Kind => StageKind.Inline;

    public IEnumerable<CsStatement> Locals(ChainShape shape, int stage) => [];

    public string Step(ChainShape shape, int stage, string current, bool discard, List<CsStatement> body) =>
        RangeRing.Behind(shape, stage, current, body);

    public IEnumerable<CsStatement> Finally(ChainShape shape, int stage) => [];

    public IEnumerable<ScratchUse> Scratch(ChainShape shape, int stage) => [];
}
