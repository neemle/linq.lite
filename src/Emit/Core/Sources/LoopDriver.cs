using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// The one loop of a segment: a fresh body per loop, the stages in order, then the sink, in the plan's direction.
internal sealed class LoopDriver(PlanSegment segment, Func<OperatorKind, IStage>? roles = null) : ILoopDriver
{
    private const string Again = "answer";

    private readonly ISource _source = CoreSources.Of(segment.Source.Kind);

    private readonly Func<OperatorKind, IStage> _roles = roles ?? CoreStages.Of;

    private static CsExpression Items => Cs.Id(CoreNames.Items);

    public Capabilities Capabilities => segment.Stages.Aggregate(
        segment.Entering(_source.Capabilities),
        (before, node) => _roles(node.Operator).After(before));

    public CsType Element => TypeText.Parse(segment.Element);

    public CsType Held => Split(true).FirstOrDefault() is { } first ? TypeText.Parse(first.Input) : Element;

    public CsExpression Length => _source.Length(Items);

    private bool Backward => Capabilities.Order == ElementOrder.Reversed;

    public CsStatement Walk(Action<LoopBody> each) => Looped(Turn(segment.Stages, each));

    public CsStatement Seek(Action<LoopBody> each) => Looped(Turn(Split(false), each));

    public CsStatement Fill(CsExpression? start, CsExpression end, Action<LoopBody, CsExpression> each)
    {
        var body = Turn(segment.Stages, turn => each(turn, Slot(start, end)));
        var bounds = new LoopBounds(start, end, Backward);
        return Around(body, _source.Indexed(segment.Source, Items, bounds, body.Statements));
    }

    public CsStatement At(CsExpression position, Action<LoopBody> each)
    {
        var body = Turn(Split(false), each);
        var type = TypeText.Parse(segment.Source.Element);
        var read = Cs.Local(type, CoreNames.Item, _source.Read(Items, position));
        var held = Cs.Binary(CsOperator.LessThan, NodeFactory.Unsigned(position), NodeFactory.Unsigned(Length));
        return Around(body, Cs.If(held, Cs.Body([read, .. body.Statements])));
    }

    // A walk from the end reads the kept element once more, as System.Linq does, before the selectors left out.
    public void Answer(LoopBody body)
    {
        if (Backward)
        {
            var type = TypeText.Parse(segment.Source.Element);
            body.Map(type, Again, _source.Read(Items, Cs.Id(CoreNames.Index)));
        }

        Step(Split(true), body);
    }

    // The stages whose selectors System.Linq leaves out, or the others.
    private IEnumerable<StageNode> Split(bool leftOut)
    {
        var elided = Capabilities.Elided;
        return segment.Stages.Where(node => elided.Contains(node.Link) == leftOut);
    }

    private CsStatement Looped(LoopBody body) => Around(body, Backward
        ? _source.Indexed(segment.Source, Items, new LoopBounds(null, Length, true), body.Statements)
        : _source.Each(segment.Source, Items, body.Statements));

    private CsExpression Slot(CsExpression? start, CsExpression end)
    {
        var index = Cs.Id(CoreNames.Index);
        return Backward ? Arithmetic.Difference(Arithmetic.Difference(end, Cs.Literal(1)), index)
            : start is null ? index
            : Arithmetic.Difference(index, start);
    }

    private static CsStatement Around(LoopBody body, CsStatement loop) =>
        body.Declared.Count + body.Finished.Count == 0
            ? loop
            : Cs.Block([.. body.Declared, loop, .. body.Finished]);

    private LoopBody Turn(IEnumerable<StageNode> stages, Action<LoopBody> each)
    {
        var body = new LoopBody();
        Step(stages, body);
        each(body);
        return body;
    }

    private void Step(IEnumerable<StageNode> stages, LoopBody body)
    {
        foreach (var node in stages)
        {
            _roles(node.Operator).Step(node, body);
        }
    }
}
