using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// One terminal body of an ordered chain; Stable is the sort System.Linq runs where equal elements are alike.
internal sealed record OrderedBody(OrderedPlan Plan, TerminalExit Exit, bool Stable)
{
    // The body of a window that leaves ranks out: only those between its bounds are asked of the sort.
    public bool Windowed { get; init; }

    public ChainShape Shape => Plan.Shape;

    public TerminalKind Kind => Shape.Plan.Terminal.Kind;

    public CsExpression Argument => Cs.Id(Shape.Plan.Terminal.Arguments[0].Name);

    public CsExpression Key(OrderedLevel level, CsExpression element) =>
        level.Identity ? element : Cs.Id(Shape.Local(level.Stage)).Call(element);

    // The element behind the Selects that follow the ordering, handed to `use`.
    public IEnumerable<CsStatement> Selected(string current, System.Func<CsExpression, IEnumerable<CsStatement>> use)
    {
        var body = new List<CsStatement>();
        var last = FusedLoop.Between(Shape, Plan.Past..Shape.Stages, current, false, body);
        body.AddRange(use(Cs.Id(last)));
        return body;
    }

    // The same for an element given as an expression.
    public IEnumerable<CsStatement> Found(
        CsExpression element,
        System.Func<CsExpression, IEnumerable<CsStatement>> use) =>
        Plan.Past == Shape.Stages
            ? use(element)
            : [Cs.Local(Plan.Element, FusedLoop.Item, element), .. Selected(FusedLoop.Item, use)];
}
