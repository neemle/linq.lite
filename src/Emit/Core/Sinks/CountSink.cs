using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// Count: a free count is the length, a walk runs the lambdas first. LongCount always walks, as System.Linq does.
internal sealed class CountSink(TerminalKind kind) : ISink
{
    public TerminalKind Kind => kind;

    public CsStatement Empty(SinkNode node, CsType element) =>
        SinkSyntax.Refusing(node, Cs.Return(Cs.Literal(0)));

    public IEnumerable<CsTypeDeclaration> Helpers(ILoopDriver driver) => [];

    public IEnumerable<CsStatement> Write(SinkNode node, ILoopDriver driver) =>
        [.. SinkSyntax.Refusals(node), .. Answer(node, driver)];

    private IEnumerable<CsStatement> Answer(SinkNode node, ILoopDriver driver) =>
        (kind == TerminalKind.Count ? driver.Capabilities.Count : CountCost.Unknown) switch
        {
            CountCost.Free => [Cs.Return(driver.Length)],
            CountCost.Walk => [driver.Walk(_ => { }), Cs.Return(driver.Length)],
            _ => Counted(node, driver),
        };

    private IEnumerable<CsStatement> Counted(SinkNode node, ILoopDriver driver)
    {
        var wide = kind is TerminalKind.LongCount or TerminalKind.LongCountPredicate;
        var count = Cs.Id(CoreNames.Count);
        var next = NodeFactory.Checked(Cs.Binary(CsOperator.Add, count, Cs.Literal(1)));
        var walk = driver.Walk(body =>
        {
            if (node.Arguments.Length > 0)
            {
                body.Test(SinkSyntax.Argument(node, 0).Call(body.Current));
            }

            body.Add(SinkSyntax.Set(count, next));
        });
        return [Cs.Local(Cs.Type(wide ? "long" : "int"), CoreNames.Count, Cs.Literal(0)), walk, Cs.Return(count)];
    }
}
