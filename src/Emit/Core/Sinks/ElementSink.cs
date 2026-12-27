using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// First, Single and Last by a predicate. System.Linq maps every element it passes, so one forward walk serves.
internal sealed class ElementSink(TerminalKind kind) : ISink
{
    private const string Found = "found";

    private const string Kept = "kept";

    private const string Fallback = "defaultValue";

    public TerminalKind Kind => kind;

    private bool Keeps => TerminalForms.Only(kind)
        || kind is TerminalKind.LastPredicate or TerminalKind.LastOrDefaultPredicate;

    public CsStatement Empty(SinkNode node, CsType element) => SinkSyntax.Refusing(node, Missing(node));

    public IEnumerable<CsTypeDeclaration> Helpers(ILoopDriver driver) => SinkSyntax.Words(kind);

    public IEnumerable<CsStatement> Write(SinkNode node, ILoopDriver driver)
    {
        var walk = driver.Walk(body => Visit(node, body));
        if (!Keeps)
        {
            return [.. SinkSyntax.Refusals(node), walk, Missing(node)];
        }

        return
        [
            .. SinkSyntax.Refusals(node),
            Cs.Local(Cs.Type("bool"), Found, Cs.Literal(false)),
            Cs.Local(driver.Element, Kept, SinkSyntax.Default()),
            walk,
            SinkSyntax.When(SinkSyntax.Not(Cs.Id(Found)), Missing(node)),
            Cs.Return(Cs.Id(Kept)),
        ];
    }

    private bool Tests => TerminalForms.TakesPredicate(kind);

    private CsStatement Missing(SinkNode node) => TerminalForms.Raises(kind)
        ? SinkSyntax.Raise(Tests ? SinkSyntax.NoMatch : SinkSyntax.NoElements)
        : Cs.Return(SinkSyntax.Given(node, Fallback) ?? SinkSyntax.Default());

    private void Visit(SinkNode node, LoopBody body)
    {
        if (Tests)
        {
            body.Test(SinkSyntax.Argument(node, 0).Call(body.Current));
        }

        if (!Keeps)
        {
            body.Add(Cs.Return(body.Current));
            return;
        }

        var found = Cs.Id(Found);
        if (TerminalForms.Only(kind))
        {
            var second = Tests ? SinkSyntax.MoreThanOneMatch : SinkSyntax.MoreThanOneElement;
            body.Add(SinkSyntax.When(found, SinkSyntax.Raise(second)));
        }

        body.Add(SinkSyntax.Set(Cs.Id(Kept), body.Current));
        body.Add(SinkSyntax.Set(found, Cs.Literal(true)));
    }
}
