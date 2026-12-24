using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A bare T[] or List<T> under a terminal that builds, compares or reads from the end: its storage is read directly.
internal static class StoredTerminal
{
    private const int StorageMajor = 10;

    private const string Source = "source";
    private const string Held = "collection";
    private const string Listed = "paired";
    private const string Size = "capacity";
    private const string Position = "position";
    private const string Others = "others";
    private const string Equality = "equality";
    private const string Generics = "global::System.Collections.Generic.";

    private static readonly Dictionary<TerminalKind, Func<ChainShape, IEnumerable<CsStatement>>> Bodies = new()
    {
        { TerminalKind.ElementAt, At },
        { TerminalKind.ElementAtOrDefault, At },
        { TerminalKind.ToHashSet, Set },
        { TerminalKind.ToDictionary, Map },
        { TerminalKind.ToDictionaryElements, Map },
        { TerminalKind.SequenceEqual, Compared },
    };

    public static bool Answers(ChainPlan plan) =>
        plan is { Stages.Length: 0, Collection: null, Opening: null, Root: RootKind.Array or RootKind.List }
        && !plan.Terminal.Viewed
        && plan.Terminal.LinqMajor >= StorageMajor
        && (TerminalForms.CountsFromEnd(plan.Terminal) || TerminalForms.Builds(plan.Terminal.Kind));

    public static IEnumerable<CsStatement> Statements(ChainShape shape) => Bodies[shape.Plan.Terminal.Kind](shape);

    private static CsExpression Items => Cs.Id(ChainShape.ItemsName);

    private static CsExpression Length(ChainShape shape) => Items.Member(shape.LengthMember);

    private static bool OverList(ChainShape shape) => shape.Plan.Root == RootKind.List;

    private static IEnumerable<CsStatement> At(ChainShape shape)
    {
        var index = Cs.Id(shape.Plan.Terminal.Arguments[0].Name);
        var value = index.Member("Value");
        var back = Arithmetic.Difference(Length(shape), value);
        yield return Cs.Var(IndexValueTerminal.Wanted, NodeFactory.Conditional(index.Member("IsFromEnd"), back, value));
        foreach (var statement in ElementAtTerminal.Indexed(shape, TerminalExit.Of(shape)))
        {
            yield return statement;
        }
    }

    // The set's own constructor over a collection: room for every element, one Add each, then the trim of a sparse set.
    private static IEnumerable<CsStatement> Set(ChainShape shape)
    {
        var set = Cs.Id(shape.Accumulator);
        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        CsExpression[] arguments = [Length(shape), .. ToHashSetTerminal.Comparers(shape)];
        yield return Cs.Local(type, shape.Accumulator, NodeFactory.New(type, arguments));
        var added = Cs.Statement(set.Member("Add").Call(Cs.Id(FusedLoop.Item)));
        yield return TypeSpelling.ForEach(shape.Element(0), FusedLoop.Item, Items, Cs.Body(added));
        yield return ToHashSetTerminal.Trimmed(set);
        yield return Cs.Return(set);
    }

    // The reference walks the span of a list here, so a selector that changes the list is not reported.
    private static IEnumerable<CsStatement> Map(ChainShape shape)
    {
        var map = Cs.Id(shape.Accumulator);
        var type = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var comparer = ToHashSetTerminal.Comparers(shape);
        if (!TerminalForms.TakesKeyValuePairs(shape.Plan.Terminal))
        {
            var none = Cs.Binary(CsOperator.Equal, Length(shape), Cs.Literal(0));
            yield return Cs.If(none, Cs.Body(Cs.Return(NodeFactory.New(type, comparer))));
        }

        CsExpression[] arguments = [Length(shape), .. comparer];
        yield return Cs.Local(type, shape.Accumulator, NodeFactory.New(type, arguments));
        var walked = OverList(shape) ? AsSpan(Items) : Items;
        var added = ToDictionaryTerminal.Added(shape, map, FusedLoop.Item);
        yield return TypeSpelling.ForEach(shape.Element(0), FusedLoop.Item, walked, Cs.Body(added));
        yield return Cs.Return(map);
    }

    // Two arrays or lists are compared as spans; else counts, then indexers, then the two enumerators.
    private static IEnumerable<CsStatement> Compared(ChainShape shape)
    {
        var element = SequenceEqualTerminal.Compared(shape);
        var second = Cs.Id(shape.Plan.Terminal.Arguments[0].Name);
        var collection = Cs.Generic(Generics + "ICollection", element);
        var held = NodeFactory.Is(second, Cs.DeclarationPattern(collection, Held));
        yield return Cs.If(held, Cs.Body([.. Spans(shape, element, second), .. Counted(shape, element)]));
        if (OverList(shape))
        {
            yield return Cs.Var(FusedLoop.Enumerator, Items.Member("GetEnumerator").Call());
        }

        var last = Cs.Return(Cs.Unary(CsOperator.Not, Cs.Id(Others).Member("MoveNext").Call()));
        CsStatement[] body = [.. SequenceEqualTerminal.Defaulted(shape, element), Walked(shape, element), last];
        foreach (var statement in SequenceEqualTerminal.Pulled(shape, element, Others, body))
        {
            yield return statement;
        }
    }

    // An array viewed as another element type, or of a derived one, gives the reference no span.
    private static IEnumerable<CsStatement> Spans(ChainShape shape, CsType element, CsExpression second)
    {
        CsStatement[] both =
        [
            Span(shape, element, second, Cs.Array(element), Itself),
            Span(shape, element, second, Cs.Generic(Generics + "List", element), AsSpan),
        ];
        if (OverList(shape))
        {
            return both;
        }

        var exact = Cs.Binary(
            CsOperator.Equal, Items.Member("GetType").Call(), NodeFactory.TypeOf(Cs.Array(element)));
        return [Cs.If(exact, Cs.Body(both))];
    }

    private static CsStatement Span(
        ChainShape shape,
        CsType element,
        CsExpression second,
        CsType type,
        Func<CsExpression, CsExpression> spanned)
    {
        var view = Cs.Generic("global::System.ReadOnlySpan", element);
        var first = OverList(shape) ? AsSpan(Items) : Items;
        var other = NodeFactory.Generic("global::System.Runtime.CompilerServices.Unsafe", "As", type).Call(second);
        var comparer = TerminalForms.Comparer(shape.Plan.Terminal) is { } given
            ? Cs.Id(given.Name)
            : Cs.Literal(null);
        var equal = NodeFactory.Generic("global::System.MemoryExtensions", "SequenceEqual", element)
            .Call(NodeFactory.Cast(view, first), NodeFactory.Cast(view, spanned(other)), comparer);
        var same = Cs.Binary(CsOperator.Equal, second.Member("GetType").Call(), NodeFactory.TypeOf(type));
        return Cs.If(same, Cs.Body(Cs.Return(equal)));
    }

    private static IEnumerable<CsStatement> Counted(ChainShape shape, CsType element)
    {
        var unequal = Cs.Binary(CsOperator.NotEqual, Length(shape), Cs.Id(Held).Member("Count"));
        yield return Cs.If(unequal, Cs.Body(Cs.Return(Cs.Literal(false))));
        var listed = Cs.Id(Listed);
        var position = Cs.Id(Position);
        var item = NodeFactory.Index(Items, position);
        var differs = Cs.Unary(
            CsOperator.Not,
            Comparer(shape, element).Member("Equals").Call(item, NodeFactory.Index(listed, position)));
        var more = Cs.Binary(CsOperator.LessThan, position, Cs.Id(Size));
        var step = new Values<CsExpression>([Cs.PostIncrement(position)]);
        var isList = NodeFactory.Is(
            Cs.Id(Held), Cs.DeclarationPattern(Cs.Generic(Generics + "IList", element), Listed));
        yield return Cs.If(
            isList,
            Cs.Body(
            [
                .. SequenceEqualTerminal.Defaulted(shape, element),
                Cs.Var(Size, Length(shape)),
                Cs.For(
                    Cs.ForVar(Position, Cs.Literal(0)),
                    more,
                    step,
                    Cs.Body(Cs.If(differs, Cs.Body(Cs.Return(Cs.Literal(false)))))),
                Cs.Return(Cs.Literal(true)),
            ]));
    }

    // An array's element is read behind the second MoveNext, as its enumerator's Current reads it.
    private static CsStatement Walked(ChainShape shape, CsType element)
    {
        var others = Cs.Id(Others);
        var enumerator = Cs.Id(FusedLoop.Enumerator);
        var position = Cs.Id(Position);
        var current = OverList(shape) ? enumerator.Member("Current") : NodeFactory.Index(Items, position);
        var equal = Comparer(shape, element).Member("Equals").Call(current, others.Member("Current"));
        var same = Cs.Binary(CsOperator.AndAlso, others.Member("MoveNext").Call(), equal);
        var body = Cs.Body(Cs.If(Cs.Unary(CsOperator.Not, same), Cs.Body(Cs.Return(Cs.Literal(false)))));
        return OverList(shape)
            ? Cs.While(enumerator.Member("MoveNext").Call(), body)
            : Cs.For(
                Cs.ForVar(Position, Cs.Literal(0)),
                Cs.Binary(CsOperator.LessThan, position, Length(shape)),
                new Values<CsExpression>([Cs.PostIncrement(position)]),
                body);
    }

    private static CsExpression Comparer(ChainShape shape, CsType element) =>
        TerminalForms.Comparer(shape.Plan.Terminal) is null
            ? SequenceEqualTerminal.Default(element)
            : Cs.Id(Equality);

    private static CsExpression Itself(CsExpression value) => value;

    private static CsExpression AsSpan(CsExpression list) => ToListNames.Marshal("AsSpan").Call(list);
}
