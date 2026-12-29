using System;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// The one loop of a segment. Walk and Fill run every stage; Seek and At leave the selectors left out to Answer.
internal interface ILoopDriver
{
    Capabilities Capabilities { get; }

    CsType Element { get; }

    CsType Held { get; }

    CsExpression Length { get; }

    BareWindow? Bare { get; }

    CsStatement Walk(Action<LoopBody> each);

    CsStatement Fill(CsExpression? start, CsExpression end, Action<LoopBody, CsExpression> each);

    CsStatement Seek(Action<LoopBody> each);

    CsStatement At(CsExpression position, Action<LoopBody> each);

    void Answer(LoopBody body);
}
