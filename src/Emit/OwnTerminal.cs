using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A bare collection that is no ICollection<T>: the reference enumerates it even to copy it, its own members do not.
internal static class OwnTerminal
{
    private static readonly Dictionary<TerminalKind, Func<ChainShape, IEnumerable<CsStatement>>> OfExact = new()
    {
        { TerminalKind.ToArray, Copied },
        { TerminalKind.ToList, shape => GrownToListTerminal.Statements(shape, TerminalExit.Of(shape)) },
        { TerminalKind.Contains, TerminalBuilder.Answered },
    };

    public static bool Answers(CollectionRoot root, TerminalKind kind) =>
        root is { IsExact: true, HoldsCount: false, Walk: CollectionWalk.Enumerator } && OfExact.ContainsKey(kind);

    public static IEnumerable<CsStatement> Statements(ChainShape shape) =>
        OfExact.TryGetValue(shape.Plan.Terminal.Kind, out var answer) ? answer(shape) : TerminalBuilder.Answered(shape);

    private static IEnumerable<CsStatement> Copied(ChainShape shape) =>
        [Cs.Return(Cs.Id(ChainShape.ItemsName).Member("ToArray").Call())];
}
