using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// Skip and Take behind a filter, counted as elements pass; a Take leaves the loop at its last one, asking no more.
internal sealed class CountStage(OperatorKind kind) : IStage
{
    private const string Passed = "passed";

    private const string Last = "last";

    private const string Once = "once";

    public OperatorKind Operator => kind;

    public EmptyAnswer OnEmptyArray => EmptyAnswer.AnswersEmpty;

    public bool Takes(IReadOnlyList<ArgumentKind> arguments) => CoreWindows.Takes(arguments);

    public string? Returns(string input, string output) => null;

    public Capabilities After(Capabilities before) => before with
    {
        Count = CountCost.Unknown,
        Access = AccessKind.Forward,
        LinqCount = LinqCount.None,
    };

    public void Step(StageNode node, LoopBody body)
    {
        var passed = Cs.Id(Passed + node.Link);
        var count = Cs.Id(node.Local);
        var counted = Cs.Statement(Arithmetic.Next(passed));
        body.Declare(NodeFactory.Int(Passed + node.Link, Cs.Literal(0)));
        if (!CoreWindows.Cuts(kind))
        {
            body.Add(Cs.If(Cs.Binary(CsOperator.LessThan, passed, count), Cs.Body(counted, Cs.Continue())));
            return;
        }

        body.Add(counted);
        body.Add(Cs.Local(Cs.Type("bool"), Last + node.Link, Cs.Binary(CsOperator.Equal, passed, count)));
        var stop = body.Stop(node.Link);
        var last = Cs.Id(Last + node.Link);
        body.Open(inner => [Single(Once + node.Link, inner), Cs.If(last, Cs.Body([.. stop]))]);
    }

    // What stands behind the Take runs in a loop of one turn, so its continue still reaches the test that leaves.
    private static CsStatement Single(string name, IReadOnlyList<CsStatement> inner)
    {
        var once = Cs.Id(name);
        return Cs.For(
            NodeFactory.Counter(name, Cs.Literal(0)),
            Cs.Binary(CsOperator.LessThan, once, Cs.Literal(1)),
            new Values<CsExpression>([Arithmetic.Next(once)]),
            Cs.Body([.. inner]));
    }
}
