using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The source's own terminal over the chain without its last link, with what DefaultIfEmpty or Reverse does to it.
internal static class ComposedTerminal
{
    private const string Produced = "produced";

    private const string Wanted = "wanted";

    public static ChainShape? Source(ChainShape shape) => Asked(shape) is { } asked
        ? shape.Before(shape.Stages - 1, asked, [])
        : null;

    public static IEnumerable<CsStatement> Statements(
        ChainShape shape,
        ChainShape source,
        TerminalExit exit,
        System.Func<ChainShape, TerminalExit, IEnumerable<CsStatement>> answer) =>
        shape.State!.Kind == UnitKind.ReversedSequence
            ? answer(source, Reversed(shape, exit))
            : Prelude(shape).Concat(answer(source, Defaulted(shape, exit)));

    private static TerminalKind? Asked(ChainShape shape) => !shape.Compact && shape.State is { IsComposed: true } state
        ? ComposedRule.Asked(state, shape.Plan.Terminal.Kind)
        : null;

    private static TerminalExit Reversed(ChainShape shape, TerminalExit exit) => shape.Plan.Terminal.Kind switch
    {
        TerminalKind.Any => Asked(shape) == TerminalKind.Any ? exit : Found(exit, false),
        TerminalKind.ToArray => exit with
        {
            Answer = array => Held(Array(shape), array, produced =>
            [
                Cs.Statement(NodeFactory.TypeReference(Cs.Type("global::System.Array")).Member("Reverse")
                    .Call(produced)),
                .. exit.Answer(produced),
            ]),
        },
        TerminalKind.ToList => exit with
        {
            Answer = list => Held(List(shape), list, produced =>
                [Cs.Statement(produced.Member("Reverse").Call()), .. exit.Answer(produced)]),
        },
        var kind when BackwardWalk.Walks(kind) => exit with
        {
            Missing = [],
            Answer = array => Held(Array(shape), array, produced =>
                BackwardWalk.Statements(shape, produced, produced.Member("Length"), exit)),
        },
        _ => exit,
    };

    private static TerminalExit Defaulted(ChainShape shape, TerminalExit exit)
    {
        var value = DefaultIfEmptyForm.Value(shape, shape.Stages - 1);
        return shape.Plan.Terminal.Kind switch
        {
            TerminalKind.Count => Counted(exit),
            TerminalKind.Any => Found(exit, true),
            TerminalKind.ElementAt or TerminalKind.ElementAtOrDefault => First(exit, value),
            TerminalKind.ToArray => Arrayed(shape, exit, value),
            TerminalKind.ToList => Listed(shape, exit, value),
            _ => exit with { Missing = [.. exit.Answer(value)] },
        };
    }

    private static TerminalExit Counted(TerminalExit exit) =>
        exit with { Answer = count => Held(Cs.Type("int"), count, produced => [OneIfNone(exit, produced)]) };

    private static TerminalExit First(TerminalExit exit, CsExpression value) => exit with
    {
        Missing =
        [
            Cs.If(Empty(Cs.Id(Wanted)), Cs.Body([.. exit.Answer(value)])),
            .. exit.Missing,
        ],
    };

    private static TerminalExit Arrayed(ChainShape shape, TerminalExit exit, CsExpression value) => exit with
    {
        Answer = array => Held(Array(shape), array, produced =>
        [
            Cs.If(Empty(produced.Member("Length")), Cs.Body([.. Single(shape, exit, value)])),
            .. exit.Answer(produced),
        ]),
    };

    private static CsType Array(ChainShape shape) => TypeSpelling.ArrayOf(shape.Element(shape.TerminalIndex));

    private static CsType List(ChainShape shape) =>
        Cs.Generic("global::System.Collections.Generic.List", shape.Element(shape.TerminalIndex));

    private static TerminalExit Listed(ChainShape shape, TerminalExit exit, CsExpression value) => exit with
    {
        Answer = list => Held(List(shape), list, produced =>
        [
            Cs.If(Empty(produced.Member("Count")), Cs.Body(Cs.Statement(produced.Member("Add").Call(value)))),
            .. exit.Answer(produced),
        ]),
    };

    private static IEnumerable<CsStatement> Prelude(ChainShape shape)
    {
        var kind = shape.Plan.Terminal.Kind;
        // Counted from the end, the position is declared where it is read from the index.
        if (kind is TerminalKind.ElementAt or TerminalKind.ElementAtOrDefault
            && !TerminalForms.CountsFromEnd(shape.Plan.Terminal))
        {
            yield return NodeFactory.Int(Wanted, Cs.Id(ElementAtTerminal.IndexName(shape)));
        }

        if (kind == TerminalKind.ToArray && SizeTells(shape))
        {
            var length = Cs.Id(ChainShape.ItemsName).Member(shape.LengthMember);
            var value = DefaultIfEmptyForm.Value(shape, shape.Stages - 1);
            yield return Cs.If(Empty(length), Cs.Body([.. Single(shape, TerminalExit.Of(shape), value)]));
        }
    }

    private static bool SizeTells(ChainShape shape) => shape.Plan.Root != RootKind.Listed && !shape.WalksWindow
        && shape.Plan.Collection is null
            or { IsExact: true, Walk: not (CollectionWalk.Interface or CollectionWalk.Segment) };

    private static TerminalExit Found(TerminalExit exit, bool otherwise) => exit with
    {
        Answer = _ => exit.Answer(Cs.Literal(true)),
        Missing = [.. exit.Answer(Cs.Literal(otherwise))],
    };

    private static IEnumerable<CsStatement> Held(
        CsType type,
        CsExpression value,
        System.Func<CsExpression, IEnumerable<CsStatement>> use) =>
        [Cs.Block([Cs.Local(type, Produced, value), .. use(Cs.Id(Produced))])];

    private static CsStatement OneIfNone(TerminalExit exit, CsExpression count) => Cs.If(
        Empty(count),
        Cs.Body([.. exit.Answer(Cs.Literal(1))]),
        Cs.Block([.. exit.Answer(count)]));

    private static CsExpression Empty(CsExpression length) =>
        Cs.Binary(CsOperator.Equal, length, Cs.Literal(0));

    private static IEnumerable<CsStatement> Single(ChainShape shape, TerminalExit exit, CsExpression value)
    {
        var one = Cs.Id("one");
        var element = shape.Element(shape.TerminalIndex);
        return
        [
            Cs.Local(Array(shape), "one", NodeFactory.NewArray(element, Cs.Literal(1))),
            Cs.Statement(Cs.Assign(NodeFactory.Index(one, Cs.Literal(0)), value)),
            .. exit.Answer(one),
        ];
    }
}
