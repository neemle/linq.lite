using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// The loops of one segment: stages, then sink; Seek and At leave the elided selectors to Answer.
internal sealed class LoopDriver(PlanSegment segment, CoreRoles? roles = null, ISource? source = null) : ILoopDriver
{
    private const string Again = "answer";

    private const string Label = "stop";

    private readonly ISource _source = source ?? CoreSources.Of(segment.Source.Kind);

    private readonly CoreRoles _roles = roles ?? CoreRoles.Registered;

    private readonly WindowLocals? _window = WindowLocals.Of(segment);

    private int _turns;

    private static CsExpression Items => Cs.Id(CoreNames.Items);

    public Capabilities Capabilities => Parted(segment.Stages.Where(Stepped).Aggregate(
        Entered,
        (before, node) => Role(node).After(before)));

    public CsType Element => TypeText.Parse(segment.Element);

    public CsType Held => Split(true).FirstOrDefault() is { } first ? TypeText.Parse(first.Input) : Element;

    public CsExpression Length => _window is null ? _source.Length(Items) : _window.Length(_source.Length(Items));

    public BareWindow? Bare => _window is null || segment.Stages.Any(Stepped) || segment.Barrier is not null
        ? null
        : new(segment.Source.Kind, segment.Element, _window.From(null), Length);

    private bool Backward => Capabilities.Order == ElementOrder.Reversed;

    private Capabilities Entered => _window is null
        ? segment.Entering(_source.Capabilities)
        : _window.Entering(segment.Entering(_source.Capabilities));

    public IEnumerable<CsStatement> Opening(Func<CsStatement>? empty)
    {
        CsStatement[] declared = _window is null ? [] : [.. _window.Declared(_source.Length(Items))];
        CsExpression[] nothing = [.. Nothing()];
        if (empty is null || nothing.Length == 0)
        {
            return declared;
        }

        var none = nothing.Aggregate((left, right) => Cs.Binary(CsOperator.OrElse, left, right));
        return [.. declared, Cs.If(none, Cs.Body(empty()))];
    }

    public CsStatement Walk(Action<LoopBody> each) => Rounds(segment.Stages, each);

    public CsStatement Seek(Action<LoopBody> each) => Rounds(Split(false), each);

    public CsStatement Fill(CsExpression? start, CsExpression end, Action<LoopBody, CsExpression> each)
    {
        var bounds = _window is null
            ? new LoopBounds(start, end, Backward)
            : new LoopBounds(_window.From(start), _window.From(end), Backward);
        var body = Turn(segment.Stages, turn => each(turn, Slot(bounds)));
        return LoopFrames.Around(body, [_source.Indexed(segment.Source, Items, bounds, body.Statements)]);
    }

    public CsStatement At(CsExpression position, Action<LoopBody> each)
    {
        var body = Turn(Split(false), each);
        var type = TypeText.Parse(segment.Source.Element);
        var found = _window is null ? position : _window.From(position);
        var read = Cs.Local(type, CoreNames.Item, _source.Read(Items, found));
        var held = Cs.Binary(CsOperator.LessThan, NodeFactory.Unsigned(position), NodeFactory.Unsigned(Length));
        return LoopFrames.Around(body, [Cs.If(held, Cs.Body([read, .. body.Statements]))]);
    }

    public void Answer(LoopBody body)
    {
        if (Backward)
        {
            var type = TypeText.Parse(segment.Source.Element);
            body.Map(type, Again, _source.Read(Items, Cs.Id(CoreNames.Index)));
        }

        Step(Split(true), body);
    }

    private Capabilities Parted(Capabilities whole) => segment.Parts.Length == 0
        ? whole
        : whole with
        {
            Count = CountCost.Unknown,
            Access = AccessKind.Forward,
            Parts = 1 + segment.Parts.Length,
            LinqCount = LinqCount.None,
        };

    private IEnumerable<StageNode> Split(bool leftOut)
    {
        var elided = Capabilities.Elided;
        return segment.Stages.Where(node => Stepped(node) && elided.Contains(node.Link) == leftOut);
    }

    private bool Stepped(StageNode node) => _window is null || !_window.Holds(node);

    private IStage Role(StageNode node) =>
        CoreWindows.Folds(node.Operator) ? new CountStage(node.Operator) : _roles.Stage(node.Operator);

    // Where the chain is an empty array to System.Linq, which runs no lambda of it: an empty window, or a Take of none.
    private IEnumerable<CsExpression> Nothing()
    {
        if (_window is not null)
        {
            yield return Cs.Binary(CsOperator.Equal, Length, Cs.Literal(0));
        }

        foreach (var node in segment.Stages.Where(node => Stepped(node) && CoreWindows.Cuts(node.Operator)))
        {
            yield return Cs.Binary(CsOperator.LessThanOrEqual, Cs.Id(node.Local), Cs.Literal(0));
        }
    }

    private CsStatement Rounds(IEnumerable<StageNode> stages, Action<LoopBody> each)
    {
        StageNode[] kept = [.. stages];
        var main = Turn(kept, each);
        var guard = main.Stops && segment.Parts.Any(part => part.Before);
        var parts = new LoopParts(segment.Parts, part => Turn(kept.Where(node => node.Link > part), each), main.Stops);
        return LoopFrames.Around(
            main,
            [
                .. parts.Round(true),
                .. LoopFrames.Guarded(guard, -1, LoopFrames.Labeled(main, Looped(main))),
                .. parts.Tails(main.Tails),
                .. parts.Round(false),
            ]);
    }

    private CsStatement Looped(LoopBody body) =>
        _window is not null ? _source.Indexed(segment.Source, Items, _window.Turns(Backward), body.Statements)
        : Backward ? _source.Indexed(segment.Source, Items, new LoopBounds(null, Length, true), body.Statements)
        : _source.Each(segment.Source, Items, body.Statements);

    private CsExpression Slot(LoopBounds bounds)
    {
        var index = Cs.Id(CoreNames.Index);
        return Backward ? Arithmetic.Difference(Arithmetic.Difference(bounds.End, Cs.Literal(1)), index)
            : bounds.Start is null ? index
            : Arithmetic.Difference(index, bounds.Start);
    }

    private LoopBody Turn(IEnumerable<StageNode> stages, Action<LoopBody> each)
    {
        var body = new LoopBody(Cs.Id(CoreNames.Item), Label + _turns++);
        Step(stages, body);
        body.Enter();
        each(body);
        return body;
    }

    private void Step(IEnumerable<StageNode> stages, LoopBody body)
    {
        foreach (var node in stages.Where(Stepped))
        {
            body.Enter();
            Role(node).Step(node, body);
        }
    }
}
