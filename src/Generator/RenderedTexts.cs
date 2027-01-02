using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using LinqLite.Emit;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Generator;

// Accepted single-chain documents the report rendered, which the source generator of the same build takes as they are.
internal static class RenderedTexts
{
    private static readonly ConcurrentDictionary<PlanDocument, string> Left = new();

    public static void Leave(PlanDocument document, string text, Func<CsDocument, string?> fault)
    {
        if (text.Length > 0 && IsOwn(fault))
        {
            Left[document] = text;
        }
    }

    public static string? Taken(PlanDocument document, Func<CsDocument, string?> fault) =>
        IsOwn(fault) && Left.TryRemove(document, out var text) ? text : null;

    public static void Forget(IEnumerable<ChainPlan> plans)
    {
        var own = new HashSet<ChainPlan>(plans);
        foreach (var document in Left.Keys.Where(document => document.Sites.Any(own.Contains)))
        {
            Left.TryRemove(document, out _);
        }
    }

    private static bool IsOwn(Func<CsDocument, string?> fault) =>
        fault == (Func<CsDocument, string?>)ModelCheck.Fault;
}
