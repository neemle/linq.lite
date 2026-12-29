using System;
using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The elements before an ordering, walked as System.Linq's iterator walks them, and the buffer they make.
internal static class OrderedSource
{
    public const string Buffer = "taken";

    public const string Count = "total";

    private const string Size = "size";

    private const string Position = "position";

    private const string Root = "read";

    private const string Kept = "kept";

    private const string Scratch = "scratch";

    private const string Builder = "builder";

    public static CsStatement Walk(
        OrderedPlan plan,
        TerminalKind asked,
        bool discard,
        Func<string, IEnumerable<CsStatement>> each) =>
        Loop(plan, plan.Shape.StateAt(plan.First)!.Walk(asked), Body(plan, discard, each));

    public static CsStatement Enumerated(OrderedPlan plan, Func<string, IEnumerable<CsStatement>> each) =>
        Loop(plan, plan.OverAnArray ? WalkForm.Array : WalkForm.Enumerator, Body(plan, false, each));

    public static CsStatement Loop(OrderedPlan plan, WalkForm form, List<CsStatement> body)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var element = plan.Shape.Element(0);
        if (form == WalkForm.Span)
        {
            var span = ToListNames.Marshal("AsSpan").Call(items);
            return TypeSpelling.ForEach(element, FusedLoop.Item, span, Cs.Body([.. body]));
        }

        if (form is WalkForm.Array or WalkForm.LiveIndex)
        {
            return Indexed(element, items, plan.RootSize, body);
        }

        return form == WalkForm.Index
            ? Cs.Block([NodeFactory.Int(Size, plan.RootSize), Indexed(element, items, Cs.Id(Size), body)])
            : TypeSpelling.ForEach(element, FusedLoop.Item, items, Cs.Body([.. body]));
    }

    public static CsStatement Counted(string name, CsExpression end, IEnumerable<CsStatement> body) =>
        Ranged(name, Cs.Literal(0), end, body);

    public static CsStatement Ranged(string name, CsExpression start, CsExpression end, IEnumerable<CsStatement> body)
    {
        var at = Cs.Id(name);
        var step = new Values<CsExpression>([Arithmetic.Next(at)]);
        var more = Cs.Binary(CsOperator.LessThan, at, end);
        return Cs.For(NodeFactory.Counter(name, start), more, step, Cs.Body([.. body]));
    }

    public static IEnumerable<CsStatement> Collected(
        OrderedPlan plan,
        CsType buffer,
        Func<CsExpression, CsExpression> allocate)
    {
        if (plan.Grouped >= 0 && !plan.FiltersBefore)
        {
            return GatheredSource.Counted(plan, allocate);
        }

        if (plan.FiltersBefore)
        {
            return
            [
                .. Built(plan, TypeSpelling.ArrayOf(plan.Element), Buffer, "ToArray", TerminalKind.ToArray),
                Cs.Statement(Cs.Assign(Cs.Id(Count), Cs.Id(Buffer).Member("Length"))),
            ];
        }

        return plan.First == 0 ? Copied(plan, buffer, allocate) : Mapped(plan, buffer, allocate);
    }

    public static CsExpression Fresh(CsType element, CsExpression length) => NodeFactory.Conditional(
        Cs.Binary(CsOperator.Equal, length, Cs.Literal(0)),
        EmptyArray.Of(element),
        NodeFactory.NewArray(element, length));

    public static CsExpression Span(OrderedPlan plan) => plan.OverAnArray
        ? NodeFactory.New(
            Cs.Generic("global::System.ReadOnlySpan", plan.Shape.Element(0)), Cs.Id(ChainShape.ItemsName))
        : ToListNames.Marshal("AsSpan").Call(Cs.Id(ChainShape.ItemsName));

    private static List<CsStatement> Body(
        OrderedPlan plan,
        bool discard,
        Func<string, IEnumerable<CsStatement>> each)
    {
        var body = new List<CsStatement>();
        var current = FusedLoop.Between(plan.Shape, 0..plan.First, FusedLoop.Item, discard, body);
        body.AddRange(each(current));
        return body;
    }

    private static CsStatement Indexed(CsType element, CsExpression items, CsExpression end, List<CsStatement> body)
    {
        var read = Cs.Local(element, FusedLoop.Item, NodeFactory.Index(items, Cs.Id(Position)));
        return Counted(Position, end, [read, .. body]);
    }

    private static IEnumerable<CsStatement> Copied(
        OrderedPlan plan,
        CsType buffer,
        Func<CsExpression, CsExpression> allocate)
    {
        var total = Cs.Id(Count);
        yield return Cs.Statement(Cs.Assign(total, plan.RootSize));
        yield return Cs.Local(buffer, Buffer, allocate(total));
        yield return Cs.Statement(Span(plan).Member("CopyTo").Call(Cs.Id(Buffer)));
    }

    private static IEnumerable<CsStatement> Mapped(
        OrderedPlan plan,
        CsType buffer,
        Func<CsExpression, CsExpression> allocate)
    {
        var total = Cs.Id(Count);
        var root = Cs.Id(Root);
        var walked = plan.OverAnArray ? plan.Shape.WalkedType : ListBuilderNames.SpanOf(plan.Shape.Element(0));
        yield return Cs.Local(walked, Root, plan.OverAnArray ? Cs.Id(ChainShape.ItemsName) : Span(plan));
        yield return Cs.Statement(Cs.Assign(total, root.Member("Length")));
        yield return Cs.Local(buffer, Buffer, allocate(total));
        var read = Cs.Local(plan.Shape.Element(0), FusedLoop.Item, NodeFactory.Index(root, Cs.Id(Position)));
        var body = Body(
            plan,
            false,
            current => [Cs.Statement(Cs.Assign(NodeFactory.Index(Cs.Id(Buffer), Cs.Id(Position)), Cs.Id(current)))]);
        yield return Counted(Position, root.Member("Length"), [read, .. body]);
    }

    public static IEnumerable<CsStatement> Built(
        OrderedPlan plan,
        CsType type,
        string name,
        string finish,
        TerminalKind asked)
    {
        var builder = Cs.Id(Builder);
        yield return Cs.Local(type, name, NodeFactory.NullForgiving(Cs.Literal(null)));
        CsStatement[] Added(string current) =>
            [Cs.Local(plan.Element, Kept, Cs.Id(current)), BuilderCalls.Add(builder, Cs.Id(Kept))];
        var walked = plan.Grouped < 0 ? Walk(plan, asked, false, Added) : GatheredSource.Walked(plan, Added);
        yield return Filled(plan.Element, walked, name, finish);
    }

    public static CsStatement Filled(CsType element, CsStatement walked, string name, string finish)
    {
        var builder = Cs.Id(Builder);
        var filled = Cs.Try(
            Cs.Body(walked, Cs.Statement(Cs.Assign(Cs.Id(name), builder.Member(finish).Call()))),
            null,
            Cs.Body(Cs.Statement(builder.Member("Dispose").Call())));
        return Cs.Block([.. BuilderCalls.Created(element, Scratch, Builder), filled]);
    }
}
