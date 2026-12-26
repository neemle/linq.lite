using System.Collections.Generic;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// What one stage keeps: declared before the loops, released on every way out, finished behind the loops.
internal sealed class LoopState
{
    public List<CsStatement> Declared { get; } = [];

    public List<CsStatement> Released { get; } = [];

    public List<CsStatement> Finished { get; } = [];
}
