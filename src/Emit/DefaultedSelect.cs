using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A Select behind DefaultIfEmpty is System.Linq's IteratorSelectIterator: it asks the iterator, then maps the answer.
internal static class DefaultedSelect
{
    private const string Mapped = "asked";

    private static readonly HashSet<TerminalKind> Asked =
    [
        TerminalKind.Any, TerminalKind.First, TerminalKind.FirstOrDefault, TerminalKind.Last,
        TerminalKind.LastOrDefault, TerminalKind.ElementAt, TerminalKind.ElementAtOrDefault,
    ];

    public static bool Applies(ChainShape shape) => !shape.Compact && Link(shape) >= 0
        && Asked.Contains(shape.Plan.Terminal.Kind);

    public static IEnumerable<CsStatement> Statements(
        ChainShape shape,
        TerminalExit exit,
        System.Func<ChainShape, TerminalExit, IEnumerable<CsStatement>> answer)
    {
        var link = Link(shape);
        var asked = shape.Plan.Terminal.Kind;
        if (asked != TerminalKind.Any)
        {
            return answer(shape.Before(link + 1, asked, [.. shape.Plan.Terminal.Arguments]), Behind(shape, exit, link));
        }

        // Over a source it counts, the iterator is known to hold an element and no selector runs.
        return shape.StateAt(link)!.CheapCount
            ? exit.Answer(Cs.Literal(true))
            : answer(
                shape.Before(link + 1, TerminalKind.First),
                Behind(shape, exit with { Answer = _ => exit.Answer(Cs.Literal(true)) }, link));
    }

    // The DefaultIfEmpty the chain's last links are all a Select behind.
    private static int Link(ChainShape shape)
    {
        var stages = shape.Plan.Stages;
        var link = stages.Length - 1;
        while (link >= 0 && stages[link].Operator == OperatorKind.Select)
        {
            link--;
        }

        return link >= 0 && link < stages.Length - 1 && stages[link].Operator
            is OperatorKind.DefaultIfEmpty or OperatorKind.DefaultIfEmptyValue
            ? link
            : -1;
    }

    private static TerminalExit Behind(ChainShape shape, TerminalExit exit, int link) => exit with
    {
        Answer = value =>
        {
            var body = new List<CsStatement> { Cs.Local(shape.Element(link + 1), Mapped, value) };
            var current = FusedLoop.Between(shape, (link + 1)..shape.Stages, Mapped, false, body);
            body.AddRange(exit.Answer(Cs.Id(current)));
            return [Cs.Block([.. body])];
        },
    };
}
