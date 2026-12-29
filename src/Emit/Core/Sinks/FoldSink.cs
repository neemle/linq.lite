using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// The three forms of Aggregate. A seeded fold over nothing still runs the result selector once.
internal sealed class FoldSink(TerminalKind kind) : ISink
{
    private const string Total = "total";

    private const string Found = "found";

    public TerminalKind Kind => kind;

    public CsStatement Empty(SinkNode node, CsType element) => SinkSyntax.Refusing(
        node,
        kind == TerminalKind.Aggregate
            ? SinkSyntax.Raise(SinkSyntax.NoElements)
            : Cs.Return(Finished(node, SinkSyntax.Argument(node, 0))));

    public IEnumerable<CsTypeDeclaration> Helpers(ILoopDriver driver) => SinkSyntax.Words(kind);

    public IEnumerable<CsStatement> Write(SinkNode node, ILoopDriver driver) =>
    [
        .. SinkSyntax.Refusals(node),
        .. kind == TerminalKind.Aggregate ? Unseeded(node, driver) : Seeded(node, driver),
    ];

    private CsExpression Finished(SinkNode node, CsExpression total) =>
        kind == TerminalKind.AggregateSelector ? SinkSyntax.Argument(node, 2).Call(total) : total;

    private IEnumerable<CsStatement> Seeded(SinkNode node, ILoopDriver driver)
    {
        var total = Cs.Id(Total);
        var func = SinkSyntax.Argument(node, 1);
        return
        [
            Cs.Local(TypeText.Parse(node.Arguments[0].TypeText), Total, SinkSyntax.Argument(node, 0)),
            driver.Walk(body => body.Add(SinkSyntax.Set(total, func.Call(total, body.Current)))),
            Cs.Return(Finished(node, total)),
        ];
    }

    private static IEnumerable<CsStatement> Unseeded(SinkNode node, ILoopDriver driver)
    {
        var total = Cs.Id(Total);
        var found = Cs.Id(Found);
        var func = SinkSyntax.Argument(node, 0);
        var walk = driver.Walk(body =>
        {
            body.Add(SinkSyntax.When(
                SinkSyntax.Not(found),
                SinkSyntax.Set(total, body.Current),
                SinkSyntax.Set(found, Cs.Literal(true)),
                Cs.Continue()));
            body.Add(SinkSyntax.Set(total, func.Call(total, body.Current)));
        });
        return
        [
            Cs.Local(Cs.Type("bool"), Found, Cs.Literal(false)),
            Cs.Local(driver.Element, Total, SinkSyntax.Default()),
            walk,
            SinkSyntax.When(SinkSyntax.Not(found), SinkSyntax.Raise(SinkSyntax.NoElements)),
            Cs.Return(total),
        ];
    }
}
