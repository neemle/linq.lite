using System.Collections.Generic;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// What one kind of link adds to the fused loop.
internal interface IStageForm
{
    StageKind Kind { get; }

    IEnumerable<CsStatement> Locals(ChainShape shape, int stage);

    string Step(ChainShape shape, int stage, string current, bool discard, List<CsStatement> body);

    IEnumerable<CsStatement> Finally(ChainShape shape, int stage);

    IEnumerable<ScratchUse> Scratch(ChainShape shape, int stage);
}
