using System;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// The one loop of a segment: a fresh body per loop, the stages in order, then the sink.
internal sealed class LoopDriver(PlanSegment segment) : ILoopDriver
{
    private readonly ISource _source = CoreSources.Of(segment.Source.Kind);

    private static CsExpression Items => Cs.Id(CoreNames.Items);

    public Capabilities Capabilities => segment.Stages.Aggregate(
        segment.Entering(_source.Capabilities),
        (before, node) => CoreStages.Of(node.Operator).After(before));

    public CsType Element => TypeText.Parse(segment.Element);

    public CsExpression Length => _source.Length(Items);

    public CsStatement Walk(Action<LoopBody> each) => _source.Each(segment.Source, Items, Turn(each).Statements);

    public CsStatement Fill(CsExpression end, Action<LoopBody> each) =>
        _source.Indexed(segment.Source, Items, end, Turn(each).Statements);

    private LoopBody Turn(Action<LoopBody> each)
    {
        var body = new LoopBody();
        foreach (var node in segment.Stages)
        {
            CoreStages.Of(node.Operator).Step(node, body);
        }

        each(body);
        return body;
    }
}
