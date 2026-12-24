using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A Skip over more than two carriers reads the counts and the length before it through one method per carrier.
internal static class CarrierBounds
{
    public const string Length = "length";

    private const string Bounds = "Bounds";
    private const string Measure = "Measure";
    private const int WrittenOut = 2;

    public static bool Shared(ChainShape owner) => owner.Level > WrittenOut && owner.RangeLinks.Count == 0;

    public static IEnumerable<CsStatement> Folded(
        ChainShape owner,
        PartitionGroup group,
        int stage,
        CsExpression chain)
    {
        if (Measures(owner, group))
        {
            yield return NodeFactory.Int(Length, Below(chain).Member(Measure).Call());
        }

        foreach (var statement in Started(owner, group))
        {
            yield return statement;
        }

        foreach (var statement in Narrowed(owner, group, stage, chain))
        {
            yield return statement;
        }
    }

    public static TypeBuilder<FileBuilder> AddTo(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        foreach (var group in shape.Groups.Where(group => group.Links.Any(link => IsReadAbove(shape, link))))
        {
            type = Measures(shape, group) ? Measured(type, shape) : type;
            type = shape.HolderLevel(group.Position) <= shape.Level ? Bounded(type, shape, group) : type;
        }

        return type;
    }

    private static bool IsReadAbove(ChainShape shape, int link)
    {
        if (link == 0 || link >= shape.Objects[^1].Stages || shape.RangeLinks.Count > 0 || !shape.MayCollapse(link))
        {
            return false;
        }

        var reader = shape.HolderLevel(link - 1);
        return shape.Plan.Stages[link].Operator == OperatorKind.Skip && reader > WrittenOut && reader > shape.Level;
    }

    private static bool Measures(ChainShape shape, PartitionGroup group) =>
        group.Window && WindowBounds.Measured(shape);

    private static IEnumerable<CsStatement> Started(ChainShape shape, PartitionGroup group) => group.Window
        ? WindowBounds.Fold(shape, [], _ => Cs.Literal(0), Cs.Id(Length))
        : SkipTakeBounds.Fold(shape, group, [], _ => Cs.Literal(0));

    private static IEnumerable<CsStatement> Narrowed(
        ChainShape shape,
        PartitionGroup group,
        int stage,
        CsExpression chain)
    {
        if (shape.HolderLevel(group.Position) < shape.Level)
        {
            yield return Cs.Statement(Below(chain).Member(group.Named(Bounds)).Call(Passed(shape, group)));
        }

        foreach (var link in group.Links.Where(link => link >= shape.FirstStage && link < stage))
        {
            var held = chain.Member(shape.Field(link));
            var op = shape.Plan.Stages[link].Operator;
            yield return Cs.Statement(group.Window
                ? WindowBounds.Narrow(shape, op, held, Cs.Id(Length))
                : SkipTakeBounds.Narrow(group, op, held));
        }
    }

    private static CsExpression[] Passed(ChainShape shape, PartitionGroup group)
    {
        CsExpression[] bounds =
        [
            NodeFactory.Ref(Cs.Id(group.Named(SkipTakeBounds.Lower))),
            NodeFactory.Ref(Cs.Id(group.Named(SkipTakeBounds.Upper))),
        ];
        return Measures(shape, group)
            ? [.. bounds, NodeFactory.Ref(Cs.Id(WindowBounds.Bare)), Cs.Id(Length)]
            : bounds;
    }

    private static TypeBuilder<FileBuilder> Measured(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        var self = NodeFactory.This();
        var length = shape.Level == 1
            ? NodeFactory.NullForgiving(self.Member(ChainShape.SourceFieldName)).Member("Length")
            : Below(self).Member(Measure).Call();
        return type.Method(Cs.Type("int"), Measure).Internal().Attribute(SiteBuilder.Inlined())
            .Body(Cs.Return(length)).End();
    }

    private static TypeBuilder<FileBuilder> Bounded(
        TypeBuilder<FileBuilder> type,
        ChainShape shape,
        PartitionGroup group)
    {
        var bound = Cs.Type(group.Window ? "int" : "long");
        var method = type.Method(Cs.Type("void"), group.Named(Bounds)).Internal().Attribute(SiteBuilder.Inlined())
            .Parameter(bound, group.Named(SkipTakeBounds.Lower), "ref")
            .Parameter(bound, group.Named(SkipTakeBounds.Upper), "ref");
        if (Measures(shape, group))
        {
            method = method.Parameter(Cs.Type("bool"), WindowBounds.Bare, "ref").Parameter(Cs.Type("int"), Length);
        }

        return method.Body([.. Narrowed(shape, group, shape.Stages, NodeFactory.This())]).End();
    }

    private static CsExpression Below(CsExpression chain) =>
        NodeFactory.NullForgiving(chain.Member(StepClass.Previous));
}
