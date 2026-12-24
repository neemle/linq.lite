using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class DeadSkip
{
    private const string Root = "root";
    private const string Form = "form";

    public static CsStatement Source(ChainShape shape, CsExpression source) =>
        Splits(shape) ? Cs.Local(shape.Root, Root, source) : Items(shape, source);

    public static CsExpression Held(ChainShape shape) =>
        Cs.Id(Splits(shape) ? Root : ChainShape.ItemsName);

    private static bool Splits(ChainShape shape) => shape.DeadSkips is not { Splits: false };

    public static IEnumerable<CsStatement> Choosing(
        ChainShape shape,
        Func<ChainShape, IEnumerable<CsStatement>> answered)
    {
        if (shape.DeadSkips is not { } tree)
        {
            return Formed(shape, answered);
        }

        return tree.Splits ? [Chosen(shape, tree, [], answered)] : answered(shape);
    }

    private static IEnumerable<CsStatement> Formed(
        ChainShape shape,
        Func<ChainShape, IEnumerable<CsStatement>> answered)
    {
        var forms = SkipForms.Reached(SkipForms.Of(shape));
        foreach (var (step, at) in forms.Where(form => form.Leaf is null).Select((form, at) => (form, at)))
        {
            var next = NodeFactory.Conditional(
                CountState.Dead(shape, step.Run), Cs.Literal(step.Dead!.Id), Cs.Literal(step.Live!.Id));
            yield return at == 0
                ? Cs.Var(Form, next)
                : Cs.If(Is(step), Cs.Body(Cs.Statement(Cs.Assign(Cs.Id(Form), next))));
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

    private static CsExpression Is(SkipForm form) =>
        Cs.Binary(CsOperator.Equal, Cs.Id(Form), Cs.Literal(form.Id));

    private static CsStatement[] Body(SkipForm form, Func<ChainShape, IEnumerable<CsStatement>> answered) =>
        [Items(form.Leaf!, Cs.Id(Root)), .. answered(form.Leaf!)];

    public static IEnumerable<ChainShape> Leaves(ChainShape shape) => shape.DeadSkips is { } tree
        ? Leaves(shape, tree, [])
        : SkipForms.Reached(SkipForms.Of(shape)).Select(form => form.Leaf).OfType<ChainShape>();

    private static IEnumerable<ChainShape> Leaves(ChainShape shape, SkipTree tree, IReadOnlyList<int> dropped) =>
        tree.Splits
            ? Leaves(shape, tree.Dead!, [.. dropped, .. tree.Run]).Concat(Leaves(shape, tree.Live!, dropped))
            : [dropped.Count == 0 ? shape : shape.Without(dropped)];

    private static CsStatement Chosen(
        ChainShape shape,
        SkipTree node,
        IReadOnlyList<int> dropped,
        Func<ChainShape, IEnumerable<CsStatement>> answered) => Cs.If(
        CountState.Dead(shape, node.Run),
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

        var leaf = dropped.Count == 0 ? shape : shape.Without(dropped);
        return [Items(leaf, Cs.Id(Root)), .. answered(leaf)];
    }

    private static CsStatement Items(ChainShape shape, CsExpression source) =>
        shape.IteratesSpan && !shape.WalksWindow
            ? Cs.Var(ChainShape.ItemsName, ToListNames.Marshal("AsSpan").Call(source))
            : Cs.Local(shape.Items, ChainShape.ItemsName, source);
}
