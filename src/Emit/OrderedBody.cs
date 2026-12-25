using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// One terminal body of an ordered chain; Stable is the sort System.Linq runs where equal elements are alike.
internal sealed record OrderedBody(OrderedPlan Plan, TerminalExit Exit, bool Stable)
{
    public bool Windowed { get; init; }

    public ChainShape Shape => Plan.Shape;

    public TerminalKind Kind => Shape.Plan.Terminal.Kind;

    public CsExpression Argument => Cs.Id(Shape.Plan.Terminal.Arguments[0].Name);

    public CsExpression Key(OrderedLevel level, CsExpression element) =>
        level.Identity ? element : Cs.Id(Shape.Local(level.Stage)).Call(element);

    // Where the Selects at the end of the chain start: System.Linq runs them on the one element it answers with.
    public int Kept
    {
        get
        {
            var at = Shape.Stages;
            while (at > Plan.Past && Shape.Plan.Stages[at - 1].Operator == OperatorKind.Select)
            {
                at--;
            }

            return at;
        }
    }

    public IEnumerable<CsStatement> Selected(
        string current,
        System.Func<CsExpression, IEnumerable<CsStatement>> use) => Selected(Plan.Past..Shape.Stages, current, use);

    public IEnumerable<CsStatement> Selected(
        System.Range stages,
        string current,
        System.Func<CsExpression, IEnumerable<CsStatement>> use)
    {
        var body = new List<CsStatement>();
        var last = FusedLoop.Between(Shape, stages, current, false, body);
        body.AddRange(use(Cs.Id(last)));
        return body;
    }

    public IEnumerable<CsStatement> Found(
        CsExpression element,
        System.Func<CsExpression, IEnumerable<CsStatement>> use) =>
        Plan.Past == Shape.Stages
            ? use(element)
            : [Cs.Local(Plan.Element, FusedLoop.Item, element), .. Selected(FusedLoop.Item, use)];
}
