using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class DeadSkip
{
    public const string Root = "root";

    private const string Form = "form";
    private const string Place = "place";

    public static CsStatement Source(ChainShape shape, CsExpression source) =>
        Rooted(shape) ? Cs.Local(shape.Root, Root, source) : Items(shape, source);

    // The items of a body that stands behind a root declared for more than one body.
    public static IEnumerable<CsStatement> Read(ChainShape shape) =>
        KeepsRoot(shape) ? [] : [Items(shape, Cs.Id(Root))];

    private static bool Rooted(ChainShape shape) => KeepsRoot(shape)
        || EmptyOperand.Chosen(shape) is not null || FromEndChoice.Of(shape) is not null;

    public static CsExpression Length(ChainShape shape) => Held(shape).Member("Length");

    public static CsExpression Held(ChainShape shape) =>
        Cs.Id(KeepsRoot(shape) ? Root : ChainShape.ItemsName);

    public static CsExpression RootLength(ChainShape shape) => Rooted(shape)
        ? Cs.Id(Root).Member(shape.Plan.Root == RootKind.Array || shape.OverGenerated ? "Length" : "Count")
        : WrappedTerminal.Length(shape);

    private static bool HoldsRoot(ChainShape shape) =>
        !shape.Compact && (shape.AsWritten || shape.DeadSkips is not { Splits: false });

    public static IEnumerable<CsStatement> Choosing(
        ChainShape shape,
        Func<ChainShape, IEnumerable<CsStatement>> answered)
    {
        if (shape.DeadSkips is not { } tree)
        {
            return Formed(shape, answered);
        }

        return tree.Splits ? [Chosen(shape, tree, [], answered)]
            : shape.AsWritten && !shape.KeepsRoot ? [Items(shape, Cs.Id(Root)), .. answered(shape)]
            : answered(shape);
    }

    private static IEnumerable<CsStatement> Formed(
        ChainShape shape,
        Func<ChainShape, IEnumerable<CsStatement>> answered)
    {
        var root = SkipForms.Of(shape);
        var forms = SkipForms.Reached(root.Form);
        var moves = forms.Any(form => form.Leaf is { MovesTheCut: true });
        if (moves)
        {
            yield return NodeFactory.Int(Place, Cs.Literal(root.Place));
        }

        foreach (var (step, at) in forms.Where(form => form.Leaf is null).Select((form, at) => (form, at)))
        {
            var dead = Dead(shape, step.Run);
            var next = NodeFactory.Conditional(
                dead, Cs.Literal(step.Dead!.Value.Form.Id), Cs.Literal(step.Live!.Value.Form.Id));
            CsStatement[] moved = moves ? [.. Moved(dead, step)] : [];
            if (at > 0)
            {
                yield return Cs.If(Is(step), Cs.Body([.. moved, Cs.Statement(Cs.Assign(Cs.Id(Form), next))]));
                continue;
            }

            foreach (var statement in moved)
            {
                yield return statement;
            }

            yield return NodeFactory.Int(Form, next);
        }

        var leaves = forms.Where(form => form.Leaf is not null).Reverse().ToList();
        var bodies = Body(leaves[0], answered);
        foreach (var leaf in leaves.Skip(1))
        {
            bodies = [Cs.If(Is(leaf), Cs.Body(Body(leaf, answered)), Cs.Block(bodies))];
        }

        foreach (var statement in bodies)
        {
            yield return statement;
        }
    }

    private static IEnumerable<CsStatement> Moved(CsExpression dead, SkipForm step)
    {
        var (skipped, cut) = (step.Dead!.Value.Place, step.Live!.Value.Place);
        if (skipped >= 0)
        {
            yield return Cs.If(dead, Cs.Body(Cs.Statement(Cs.Assign(Cs.Id(Place), Cs.Literal(skipped)))));
        }

        if (cut >= 0)
        {
            yield return Cs.If(
                Cs.Unary(CsOperator.Not, dead),
                Cs.Body(Cs.Statement(Cs.Assign(Cs.Id(Place), Cs.Literal(cut)))));
        }
    }

    private static CsExpression Is(SkipForm form) =>
        Cs.Binary(CsOperator.Equal, Cs.Id(Form), Cs.Literal(form.Id));

    private static CsStatement[] Body(SkipForm form, Func<ChainShape, IEnumerable<CsStatement>> answered) =>
        [Items(form.Leaf!, Cs.Id(Root)), .. answered(form.Leaf!)];

    public static IEnumerable<ChainShape> Leaves(ChainShape shape) => shape.DeadSkips is { } tree
        ? Leaves(shape, tree, [])
        : SkipForms.Reached(SkipForms.Of(shape).Form).Select(form => form.Leaf).OfType<ChainShape>();

    private static IEnumerable<ChainShape> Leaves(ChainShape shape, SkipTree tree, IReadOnlyList<int> dropped) =>
        tree.Splits
            ? Leaves(shape, tree.Dead!, [.. dropped, .. tree.Run]).Concat(Leaves(shape, tree.Live!, dropped))
            : [dropped.Count == 0 ? shape : shape.Without(dropped)];

    private static CsStatement Chosen(
        ChainShape shape,
        SkipTree node,
        IReadOnlyList<int> dropped,
        Func<ChainShape, IEnumerable<CsStatement>> answered) => Cs.If(
        Dead(shape, node.Run),
        Cs.Body(Arm(shape, node.Dead!, [.. dropped, .. node.Run], answered)),
        Cs.Block(Arm(shape, node.Live!, dropped, answered)));

    private static CsStatement[] Arm(
        ChainShape shape,
        SkipTree tree,
        IReadOnlyList<int> dropped,
        Func<ChainShape, IEnumerable<CsStatement>> answered)
    {
        if (tree.Splits)
        {
            return [Chosen(shape, tree, dropped, answered)];
        }

        var leaf = dropped.Count == 0 ? shape : SkippedWrapper.Trimmed(shape.Without(dropped));
        return leaf.KeepsRoot ? [.. answered(leaf)] : [Items(leaf, Cs.Id(Root)), .. answered(leaf)];
    }

    public static CsExpression Dead(ChainShape shape, IReadOnlyList<int> run)
    {
        if (!shape.AsWritten)
        {
            return CountState.Dead(shape, run);
        }

        if (shape.Groups.FirstOrDefault(group => group.Links.SequenceEqual(run)) is { } whole)
        {
            var lower = Cs.Id(whole.Named(SkipTakeBounds.Lower));
            return Cs.Binary(CsOperator.Equal, lower, Cs.Literal(0));
        }

        return run
            .Select(link => (CsExpression)Cs.Binary(
                CsOperator.LessThanOrEqual, Cs.Id(shape.Local(link)), Cs.Literal(0)))
            .Aggregate((all, one) => Cs.Binary(CsOperator.AndAlso, all, one));
    }

    private static bool KeepsRoot(ChainShape shape) => shape.KeepsRoot || HoldsRoot(shape);

    public static CsStatement Items(ChainShape shape, CsExpression source) =>
        Cs.Local(
            shape.WalkedType,
            ChainShape.ItemsName,
            shape.WalksSpan ? ToListNames.Marshal("AsSpan").Call(source) : source);
}
