using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// SequenceEqual: the chain pushes, the second is pulled; a null comparer is defaulted only behind both enumerators.
internal static class SequenceEqualTerminal
{
    private const string Others = "others";
    private const string Remaining = "remaining";
    private const string Only = "only";
    private const string Equality = "equality";
    private const string Held = "collection";
    private const string Listed = "paired";
    private const string Size = "capacity";
    private const string Position = "position";
    private const string Moved = "moved";
    private const string Generics = "global::System.Collections.Generic.";

    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit)
    {
        var element = Compared(shape);
        if (shape.State is { IsCollection: true })
        {
            yield return Indexed(shape, element, exit);
        }

        var walked = SegmentWalk.Over(shape, shape.Stages, false, current => Matched(shape, current, exit));
        var last = Cs.Unary(CsOperator.Not, Cs.Id(Others).Member("MoveNext").Call());
        CsStatement[] body = [.. Defaulted(shape, element), .. walked, .. exit.Answer(last)];
        foreach (var statement in HeldWalk.Around(shape, Pulled(shape, element, Others, body)))
        {
            yield return statement;
        }
    }

    public static IEnumerable<CsStatement> Defaulted(ChainShape shape, CsType element) =>
        TerminalForms.Comparer(shape.Plan.Terminal) is { } given
            ?
            [
                Cs.Local(
                    Cs.Generic(Generics + "IEqualityComparer", element),
                    Equality,
                    Cs.Binary(CsOperator.Coalesce, Cs.Id(given.Name), Default(element))),
            ]
            : [];

    public static IEnumerable<CsStatement> Absent(ChainShape shape)
    {
        var element = Compared(shape);
        var only = Cs.Id(Only);
        var list = NodeFactory.As(Cs.Generic(Generics + "IList", element), only);
        yield return Cs.If(
            Holds(shape, element, Only),
            Cs.Body(
                Cs.If(
                    Cs.Binary(CsOperator.NotEqual, only.Member("Count"), Cs.Literal(0)),
                    Cs.Body(Cs.Return(Cs.Literal(false)))),
                Cs.If(
                    Cs.Binary(CsOperator.NotEqual, list, Cs.Literal(null)),
                    Cs.Body(Cs.Return(Cs.Literal(true))))));
        var last = Cs.Unary(CsOperator.Not, Cs.Id(Remaining).Member("MoveNext").Call());
        foreach (var statement in Pulled(shape, element, Remaining, [Cs.Return(last)]))
        {
            yield return statement;
        }
    }

    public static IEnumerable<CsStatement> Pulled(ChainShape shape, CsType element, string name, CsStatement[] body)
    {
        var others = Cs.Id(name);
        var type = Cs.Generic(Generics + "IEnumerator", element);
        yield return Cs.Local(type, name, Second(shape).Member("GetEnumerator").Call());
        var given = Cs.Binary(CsOperator.NotEqual, others, Cs.Literal(null));
        var disposed = Cs.If(given, Cs.Body(Cs.Statement(others.Member("Dispose").Call())));
        yield return Cs.Try(Cs.Body(body), null, Cs.Body(disposed));
    }

    private static IEnumerable<CsStatement> Matched(ChainShape shape, string current, TerminalExit exit)
    {
        var others = Cs.Id(Others);
        var equal = Comparer(shape).Member("Equals").Call(Cs.Id(current), others.Member("Current"));
        CsExpression moved = others.Member("MoveNext").Call();
        if (shape.Plan.Stages.Length > 0 && current == FusedLoop.Item)
        {
            yield return Cs.Local(Cs.Type("bool"), Moved, moved);
            moved = Cs.Id(Moved);
        }

        var same = Cs.Binary(CsOperator.AndAlso, moved, equal);
        yield return Cs.If(Cs.Unary(CsOperator.Not, same), Cs.Body([.. exit.Answer(Cs.Literal(false))]));
    }

    private static CsStatement Indexed(ChainShape shape, CsType element, TerminalExit exit)
    {
        var size = Cs.Id(Size);
        var held = Cs.Id(Held);
        var listed = Cs.Id(Listed);
        var position = Cs.Id(Position);
        var item = WindowTerminal.Element(shape.IsWindow ? WindowTerminal.Offset(position) : position);
        var differs = Cs.Unary(
            CsOperator.Not,
            Comparer(shape).Member("Equals").Call(item, NodeFactory.Index(listed, position)));
        CsStatement[] compared =
        [
            .. WindowTerminal.Recounted(shape, position),
            Cs.If(differs, Cs.Body([.. exit.Answer(Cs.Literal(false))])),
        ];
        var more = Cs.Binary(CsOperator.LessThan, position, size);
        var step = new Values<CsExpression>([Arithmetic.Next(position)]);
        var isList = NodeFactory.Is(held, Cs.DeclarationPattern(Cs.Generic(Generics + "IList", element), Listed));
        var (counting, whole) = CheapCount.Of(shape);
        var counted = Cs.Block([.. counting, Cs.Statement(Cs.Assign(size, whole))]);
        CsStatement[] again = shape.Plan.Root is RootKind.List or RootKind.Listed ? [counted] : [];
        return Cs.If(
            Holds(shape, element, Held),
            Cs.Body(
                NodeFactory.Int(Size, Cs.Literal(0)),
                counted,
                Cs.If(
                    Cs.Binary(CsOperator.NotEqual, size, held.Member("Count")),
                    Cs.Body([.. exit.Answer(Cs.Literal(false))])),
                Cs.If(
                    isList,
                    Cs.Body(
                    [
                        .. Defaulted(shape, element),
                        .. again,
                        Cs.For(NodeFactory.Counter(Position, Cs.Literal(0)), more, step, Cs.Body(compared)),
                        .. exit.Answer(Cs.Literal(true)),
                    ]))));
    }

    private static CsExpression Holds(ChainShape shape, CsType element, string name) =>
        NodeFactory.Is(Second(shape), Cs.DeclarationPattern(Cs.Generic(Generics + "ICollection", element), name));

    private static CsExpression Second(ChainShape shape) => Cs.Id(shape.Plan.Terminal.Arguments[0].Name);

    private static CsExpression Comparer(ChainShape shape) =>
        TerminalForms.Comparer(shape.Plan.Terminal) is null
            ? Default(Compared(shape))
            : Cs.Id(Equality);

    public static CsType Compared(ChainShape shape) => shape.Signature.SourceElement is { } bound
        ? TypeText.Parse(bound)
        : shape.Element(shape.TerminalIndex);

    public static CsExpression Default(CsType element) => NodeFactory
        .TypeReference(Cs.Generic(Generics + "EqualityComparer", element))
        .Member("Default");
}
