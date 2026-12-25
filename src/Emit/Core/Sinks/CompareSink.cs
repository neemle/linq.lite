using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// SequenceEqual: the chain pushes and the second sequence is pulled, one step behind each element.
internal sealed class CompareSink : ISink
{
    private const string Others = "others";

    private const string Remaining = "remaining";

    private const string Only = "only";

    private const string Equality = "equality";

    private const string Comparer = "comparer";

    private const string Generics = "global::System.Collections.Generic.";

    public TerminalKind Kind => TerminalKind.SequenceEqual;

    // Over an empty array System.Linq asks a collection for its count before it enumerates.
    public CsStatement Empty(SinkNode node, CsType element)
    {
        var only = Cs.Id(Only);
        var collection = Cs.DeclarationPattern(Cs.Generic(Generics + "ICollection", element), Only);
        var list = NodeFactory.As(Cs.Generic(Generics + "IList", element), only);
        var last = SinkSyntax.Not(Cs.Id(Remaining).Member("MoveNext").Call());
        var counted = SinkSyntax.When(
            NodeFactory.Is(SinkSyntax.Argument(node, 0), collection),
            SinkSyntax.When(
                Cs.Binary(CsOperator.NotEqual, only.Member("Count"), Cs.Literal(0)),
                Cs.Return(Cs.Literal(false))),
            SinkSyntax.When(
                Cs.Binary(CsOperator.NotEqual, list, Cs.Literal(null)),
                Cs.Return(Cs.Literal(true))));
        return SinkSyntax.Refusing(node, [counted, .. Pulled(node, element, Remaining, [Cs.Return(last)])]);
    }

    public IEnumerable<CsTypeDeclaration> Helpers(ILoopDriver driver) => [];

    public IEnumerable<CsStatement> Write(SinkNode node, ILoopDriver driver)
    {
        var others = Cs.Id(Others);
        var given = SinkSyntax.Given(node, Comparer);
        var standard = SinkSyntax.Comparer("EqualityComparer", driver.Element);
        var equality = given is null ? standard : Cs.Id(Equality);
        CsStatement[] defaulted = given is null
            ? []
            : [Cs.Var(Equality, Cs.Binary(CsOperator.Coalesce, given, standard))];
        var walk = driver.Walk(body => body.Add(SinkSyntax.When(
            Cs.Binary(
                CsOperator.OrElse,
                SinkSyntax.Not(others.Member("MoveNext").Call()),
                SinkSyntax.Not(equality.Member("Equals").Call(body.Current, others.Member("Current")))),
            Cs.Return(Cs.Literal(false)))));
        var last = SinkSyntax.Not(others.Member("MoveNext").Call());
        return
        [
            .. SinkSyntax.Refusals(node),
            .. Pulled(node, driver.Element, Others, [.. defaulted, walk, Cs.Return(last)]),
        ];
    }

    private static IEnumerable<CsStatement> Pulled(SinkNode node, CsType element, string name, CsStatement[] body)
    {
        var others = Cs.Id(name);
        var type = Cs.Generic(Generics + "IEnumerator", element);
        yield return Cs.Local(type, name, SinkSyntax.Argument(node, 0).Member("GetEnumerator").Call());
        var held = Cs.Binary(CsOperator.NotEqual, others, Cs.Literal(null));
        var disposed = SinkSyntax.When(held, Cs.Statement(others.Member("Dispose").Call()));
        yield return Cs.Try(Cs.Body(body), null, Cs.Body(disposed));
    }
}
