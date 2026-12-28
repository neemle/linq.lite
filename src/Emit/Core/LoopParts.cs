using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// The loops beside the source loop, one over an item or an operand each, with the stages behind its link.
internal sealed class LoopParts(EquatableArray<SegmentPart> parts, Func<int, LoopBody> behind, bool stops)
{
    private const string Once = "once";

    public IEnumerable<CsStatement> Round(bool before) =>
        parts.Where(part => part.Before == before).SelectMany(Over);

    public IEnumerable<CsStatement> Tails(IEnumerable<LoopTail> tails) => tails.SelectMany(tail =>
    {
        var body = behind(tail.Link);
        var loop = Single(body, tail.Type, tail.Value);
        var round = LoopFrames.Guarded(stops, tail.Link, LoopFrames.Labeled(body, loop));
        return (IEnumerable<CsStatement>)[Cs.If(tail.When, Cs.Body([.. round]))];
    });

    private IReadOnlyList<CsStatement> Over(SegmentPart part)
    {
        var body = behind(part.Link);
        var element = TypeText.Parse(part.Element);
        var loop = part.Operand is { } kind
            ? CoreSources.Of(kind).Each(new SourceNode(kind, part.Element), Cs.Id(part.Local), body.Statements)
            : Single(body, element, Cs.Id(part.Local));
        return LoopFrames.Guarded(stops, part.Link, LoopFrames.Labeled(body, loop));
    }

    private static CsStatement Single(LoopBody body, CsType type, CsExpression value)
    {
        var once = Cs.Id(Once);
        return Cs.For(
            NodeFactory.Counter(Once, Cs.Literal(0)),
            Cs.Binary(CsOperator.LessThan, once, Cs.Literal(1)),
            new Values<CsExpression>([Arithmetic.Next(once)]),
            Cs.Body([Cs.Local(type, CoreNames.Item, value), .. body.Statements]));
    }
}
