using System;
using System.Collections.Concurrent;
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

    public static void Forget() => Left.Clear();

    private static bool IsOwn(Func<CsDocument, string?> fault) =>
        fault == (Func<CsDocument, string?>)ModelCheck.Fault;
}
