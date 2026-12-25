using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// Last and ElementAt answer with one element: read by its position, met first from the end, or counted in turn.
internal sealed class PositionSink(TerminalKind kind) : ISink
{
    private const string Found = "found";

    private const string Kept = "kept";

    private const string Fallback = "defaultValue";

    public TerminalKind Kind => kind;

    private bool Indexes => TerminalForms.Argument(kind) == TerminalArgumentForm.Index;

    public CsStatement Empty(SinkNode node, CsType element) => SinkSyntax.Refusing(node, Missing(node));

    public IEnumerable<CsTypeDeclaration> Helpers(ILoopDriver driver) => [];

    public IEnumerable<CsStatement> Write(SinkNode node, ILoopDriver driver) =>
        ByPosition(driver.Capabilities) ? Read(node, driver)
        : Indexes ? Counted(node, driver)
        : driver.Capabilities.Order == ElementOrder.Reversed
            ? [driver.Seek(body => Answered(driver, body)), Missing(node)]
            : Scanned(node, driver);

    // Where System.Linq leaves the other elements' selectors out and positions hold, one element is read.
    private static bool ByPosition(Capabilities capabilities) =>
        capabilities.Access == AccessKind.Indexed && capabilities.Elided.Length > 0;

    private static void Answered(ILoopDriver driver, LoopBody body)
    {
        driver.Answer(body);
        body.Add(Cs.Return(body.Current));
    }

    private CsStatement Missing(SinkNode node) =>
        TerminalForms.Raises(kind) ? SinkSyntax.Raise(SinkSyntax.NoElements)
        : kind == TerminalKind.ElementAt ? Cs.Throw(NodeFactory.New(
            Cs.Type("global::System.ArgumentOutOfRangeException"), Cs.Literal(CoreNames.Index)))
        : Cs.Return(SinkSyntax.Given(node, Fallback) ?? SinkSyntax.Default());

    private IEnumerable<CsStatement> Read(SinkNode node, ILoopDriver driver)
    {
        var position = Indexes
            ? SinkSyntax.Argument(node, 0)
            : Arithmetic.Difference(driver.Length, Cs.Literal(1));
        return [driver.At(position, body => Answered(driver, body)), Missing(node)];
    }

    private IEnumerable<CsStatement> Counted(SinkNode node, ILoopDriver driver)
    {
        var index = SinkSyntax.Argument(node, 0);
        var walk = driver.Seek(body =>
        {
            var hit = new LoopBody(body.Current);
            Answered(driver, hit);
            body.Add(SinkSyntax.When(Cs.Binary(CsOperator.Equal, index, Cs.Literal(0)), [.. hit.Statements]));
            body.Add(Cs.Statement(Arithmetic.Previous(index)));
        });
        var positive = Cs.Binary(CsOperator.GreaterThanOrEqual, index, Cs.Literal(0));
        return [SinkSyntax.When(positive, walk), Missing(node)];
    }

    private IEnumerable<CsStatement> Scanned(SinkNode node, ILoopDriver driver)
    {
        var found = Cs.Id(Found);
        var walk = driver.Seek(body =>
        {
            body.Add(SinkSyntax.Set(Cs.Id(Kept), body.Current));
            body.Add(SinkSyntax.Set(found, Cs.Literal(true)));
        });
        var answer = new LoopBody(Cs.Id(Kept));
        driver.Answer(answer);
        return
        [
            Cs.Local(Cs.Type("bool"), Found, Cs.Literal(false)),
            Cs.Local(driver.Held, Kept, SinkSyntax.Default()),
            walk,
            SinkSyntax.When(SinkSyntax.Not(found), Missing(node)),
            .. answer.Statements,
            Cs.Return(answer.Current),
        ];
    }
}
