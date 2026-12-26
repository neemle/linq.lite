using System;
using System.Collections.Generic;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Statements that answer or fall through; Always when nothing falls through, so that no unreachable text follows.
internal sealed record PartTry(IReadOnlyList<CsStatement> Statements, bool Always = false)
{
    public PartTry Else(Func<PartTry> next)
    {
        if (Always)
        {
            return this;
        }

        var later = next();
        return new PartTry([.. Statements, .. later.Statements], later.Always);
    }
}
