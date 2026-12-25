using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A link that takes the rest of the loop body marks its place; the mark is replaced when the walk is put together.
internal static class LoopScopes
{
    private static readonly ConditionalWeakTable<CsStatement, Scope> Marks = new();

    public static void Open(
        List<CsStatement> body,
        Func<List<CsStatement>, (List<CsStatement> Loop, List<CsStatement> After)> close)
    {
        var mark = Cs.Statement(Cs.Id("scope"));
        Marks.Add(mark, new Scope(close));
        body.Add(mark);
    }

    public static (List<CsStatement> Loop, List<CsStatement> After) Closed(IReadOnlyList<CsStatement> body)
    {
        for (var at = 0; at < body.Count; at++)
        {
            if (!Marks.TryGetValue(body[at], out var scope))
            {
                continue;
            }

            var (rest, later) = Closed([.. body.Skip(at + 1)]);
            var (loop, after) = scope.Close(rest);
            return ([.. body.Take(at), .. loop], [.. after, .. later]);
        }

        return ([.. body], []);
    }

    private sealed class Scope(Func<List<CsStatement>, (List<CsStatement> Loop, List<CsStatement> After)> close)
    {
        public Func<List<CsStatement>, (List<CsStatement> Loop, List<CsStatement> After)> Close { get; } = close;
    }
}
