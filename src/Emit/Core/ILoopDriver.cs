using System;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// The one loop of a segment. Length needs a count that is not Unknown; Fill needs that and indexed access.
internal interface ILoopDriver
{
    Capabilities Capabilities { get; }

    CsType Element { get; }

    CsExpression Length { get; }

    CsStatement Walk(Action<LoopBody> each);

    CsStatement Fill(CsExpression end, Action<LoopBody> each);
}
