using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// Any, All and Contains leave at the deciding element. Any over a count System.Linq reads cheaply runs no lambda.
internal sealed class SearchSink(TerminalKind kind) : ISink
{
    private const string Comparer = "comparer";

    public TerminalKind Kind => kind;

    public CsStatement Empty(SinkNode node, CsType element) =>
        SinkSyntax.Refusing(node, Cs.Return(Cs.Literal(kind == TerminalKind.AllPredicate)));

    public IEnumerable<CsTypeDeclaration> Helpers(ILoopDriver driver) => [];

    public IEnumerable<CsStatement> Write(SinkNode node, ILoopDriver driver)
    {
        if (kind == TerminalKind.Any && Cheap(driver.Capabilities))
        {
            return [Cs.Return(Cs.Binary(CsOperator.NotEqual, driver.Length, Cs.Literal(0)))];
        }

        var every = kind == TerminalKind.AllPredicate;
        return [.. SinkSyntax.Refusals(node), Looped(node, driver), Cs.Return(Cs.Literal(every))];
    }

    // Selects over an indexed source; over a collection without positions System.Linq maps the first element.
    private static bool Cheap(Capabilities capabilities) =>
        capabilities.Count != CountCost.Unknown && capabilities.Access == AccessKind.Indexed;

    private static CsStatement Leaving(CsExpression test, bool answer) =>
        SinkSyntax.When(test, Cs.Return(Cs.Literal(answer)));

    private static CsStatement Equated(ILoopDriver driver, CsExpression value, CsExpression equality) =>
        driver.Walk(body => body.Add(Leaving(equality.Member("Equals").Call(body.Current, value), true)));

    // No comparer: the default one is called directly, in a loop of its own.
    private static CsStatement Chosen(SinkNode node, ILoopDriver driver)
    {
        var value = SinkSyntax.Argument(node, 0);
        var comparer = Cs.Id(Comparer);
        return Cs.If(
            Cs.Binary(CsOperator.Equal, comparer, Cs.Literal(null)),
            Cs.Body(Equated(driver, value, SinkSyntax.Comparer("EqualityComparer", driver.Element))),
            Cs.Block([Equated(driver, value, comparer)]));
    }

    private CsStatement Looped(SinkNode node, ILoopDriver driver) => kind switch
    {
        TerminalKind.Contains => Equated(
            driver, SinkSyntax.Argument(node, 0), SinkSyntax.Comparer("EqualityComparer", driver.Element)),
        TerminalKind.ContainsComparer => Chosen(node, driver),
        _ => driver.Walk(body => body.Add(Decided(node, body.Current))),
    };

    private CsStatement Decided(SinkNode node, CsExpression current)
    {
        if (kind == TerminalKind.Any)
        {
            return Cs.Return(Cs.Literal(true));
        }

        var test = SinkSyntax.Argument(node, 0).Call(current);
        return kind == TerminalKind.AllPredicate ? Leaving(SinkSyntax.Not(test), false) : Leaving(test, true);
    }
}
