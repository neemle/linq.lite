using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// SequenceEqual: the chain pushes, the second sequence is pulled; a window and a bare Range or Repeat are lists and
// are compared by index.
internal static class SequenceEqualTerminal
{
    private const string Others = "others";
    // The guard of an empty array stands before the body in one method, so its locals carry names of their own.
    private const string Remaining = "remaining";
    private const string Only = "only";
    private const string Equality = "equality";
    private const string Held = "collection";
    private const string Listed = "paired";
    private const string Size = "capacity";
    private const string Position = "position";
    private const string Generics = "global::System.Collections.Generic.";

    public static IEnumerable<CsStatement> Statements(ChainShape shape, TerminalExit exit)
    {
        var element = Compared(shape);
        if (shape.State is { IsCollection: true })
        {
            yield return Indexed(shape, element, exit);
        }

        var walked = SegmentWalk.Over(shape, shape.Stages, false, current => [Matched(shape, current, exit)]);
        var last = Cs.Unary(CsOperator.Not, Cs.Id(Others).Member("MoveNext").Call());
        CsStatement[] body = [.. Defaulted(shape, element), .. walked, .. exit.Answer(last)];
        foreach (var statement in Pulled(shape, element, Others, body))
        {
            yield return statement;
        }
    }

    // A null comparer becomes the default one where System.Linq makes it so: behind the counts and both enumerators.
    private static IEnumerable<CsStatement> Defaulted(ChainShape shape, CsType element) =>
        TerminalForms.Comparer(shape.Plan.Terminal) is { } given
            ? [Cs.Var(Equality, Cs.Binary(CsOperator.Coalesce, Cs.Id(given.Name), Default(element)))]
            : [];

    // Over an empty array: a collection answers by its count, a list of none without an enumerator.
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

    // The second enumerator is made before the chain is walked and disposed where one was given.
    private static IEnumerable<CsStatement> Pulled(ChainShape shape, CsType element, string name, CsStatement[] body)
    {
        var others = Cs.Id(name);
        var type = Cs.Generic(Generics + "IEnumerator", element);
        yield return Cs.Local(type, name, Second(shape).Member("GetEnumerator").Call());
        var given = Cs.Binary(CsOperator.NotEqual, others, Cs.Literal(null));
        var disposed = Cs.If(given, Cs.Body(Cs.Statement(others.Member("Dispose").Call())));
        yield return Cs.Try(Cs.Body(body), null, Cs.Body(disposed));
    }

    private static CsStatement Matched(ChainShape shape, string current, TerminalExit exit)
    {
        var others = Cs.Id(Others);
        var equal = Comparer(shape).Member("Equals").Call(Cs.Id(current), others.Member("Current"));
        var same = Cs.Binary(CsOperator.AndAlso, others.Member("MoveNext").Call(), equal);
        return Cs.If(Cs.Unary(CsOperator.Not, same), Cs.Body([.. exit.Answer(Cs.Literal(false))]));
    }

    // Two collections: unequal counts answer at once; two lists are read by index, a list's count read again first.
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
        var step = new Values<CsExpression>([Cs.PostIncrement(position)]);
        var isList = NodeFactory.Is(held, Cs.DeclarationPattern(Cs.Generic(Generics + "IList", element), Listed));
        var (counting, whole) = CheapCount.Of(shape);
        var counted = Cs.Block([.. counting, Cs.Statement(Cs.Assign(size, whole))]);
        CsStatement[] again = shape.Plan.Root is RootKind.List or RootKind.Listed ? [counted] : [];
        return Cs.If(
            Holds(shape, element, Held),
            Cs.Body(
                Cs.Var(Size, Cs.Literal(0)),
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
                        Cs.For(Cs.ForVar(Position, Cs.Literal(0)), more, step, Cs.Body(compared)),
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

    // The element as the call binds it: the chain's own, or the nullable spelling the second sequence gave it.
    private static CsType Compared(ChainShape shape) => shape.Signature.SourceElement is { } bound
        ? TypeText.Parse(bound)
        : shape.Element(shape.TerminalIndex);

    private static CsExpression Default(CsType element) => NodeFactory
        .TypeReference(Cs.Generic(Generics + "EqualityComparer", element))
        .Member("Default");
}
