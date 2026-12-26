using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// The two locals a window is read between, moved by each Skip and Take; live, a list's count is read every turn.
internal sealed class WindowLocals(StageNode[] links, bool live)
{
    private const string Start = "windowStart";

    private const string End = "windowEnd";

    private static CsExpression First => Cs.Id(Start);

    private static CsExpression Last => Cs.Id(End);

    public static WindowLocals? Of(PlanSegment segment) => segment.Window.Length == 0
        ? null
        : new(
            [.. segment.Stages.Where(node => segment.Window.Contains(node.Link))],
            segment.Source.Kind == SourceKind.List);

    public bool Holds(StageNode node) => links.Any(link => link.Link == node.Link);

    public Capabilities Entering(Capabilities before) => before with
    {
        Access = AccessKind.Indexed,
        Elided = EquatableArray.From(before.Elided.Concat(links.Select(link => link.Link))),
    };

    public IEnumerable<CsStatement> Declared(CsExpression held)
    {
        yield return NodeFactory.Int(Start, Cs.Literal(0));
        yield return NodeFactory.Int(End, live ? Cs.Literal(int.MaxValue) : held);
        foreach (var link in links)
        {
            var room = Arithmetic.Difference(Last, First);
            var moved = Arithmetic.Sum(First, Math("Clamp").Call(Cs.Id(link.Local), Cs.Literal(0), room));
            yield return Cs.Statement(Cs.Assign(CoreWindows.Cuts(link.Operator) ? Last : First, moved));
        }
    }

    public CsExpression Length(CsExpression held) => live
        ? Math("Max").Call(Arithmetic.Difference(Math("Min").Call(held, Last), First), Cs.Literal(0))
        : Arithmetic.Difference(Last, First);

    public LoopBounds Turns(bool fromEnd) => new(First, Last, fromEnd, live);

    public CsExpression From(CsExpression? position) => position is null ? First : Arithmetic.Sum(First, position);

    private static CsExpression Math(string method) =>
        NodeFactory.TypeReference(Cs.Type("global::System.Math")).Member(method);
}
