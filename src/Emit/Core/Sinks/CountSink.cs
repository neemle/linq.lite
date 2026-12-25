using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// A free count is the length; a walk runs the lambdas first; behind a filter the walk counts.
internal sealed class CountSink : ISink
{
    public TerminalKind Kind => TerminalKind.Count;

    public CsStatement Empty(SinkNode node, CsType element) => Cs.Return(Cs.Literal(0));

    public IEnumerable<CsTypeDeclaration> Helpers(ILoopDriver driver) => [];

    public IEnumerable<CsStatement> Write(SinkNode node, ILoopDriver driver) => driver.Capabilities.Count switch
    {
        CountCost.Free => [Cs.Return(driver.Length)],
        CountCost.Walk => [driver.Walk(_ => { }), Cs.Return(driver.Length)],
        _ => Counted(driver),
    };

    private static IEnumerable<CsStatement> Counted(ILoopDriver driver)
    {
        var count = Cs.Id(CoreNames.Count);
        var next = NodeFactory.Checked(Cs.Binary(CsOperator.Add, count, Cs.Literal(1)));
        return
        [
            NodeFactory.Int(CoreNames.Count, Cs.Literal(0)),
            driver.Walk(body => body.Add(Cs.Statement(Cs.Assign(count, next)))),
            Cs.Return(count),
        ];
    }
}
