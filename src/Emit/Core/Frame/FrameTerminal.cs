using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// The interceptor empties the carrier and gives it back; the loop runs in a method that holds nothing else.
internal static class FrameTerminal
{
    public static TypeBuilder<FileBuilder> AddTo(TypeBuilder<FileBuilder> type, CorePlan plan, FrameSource root)
    {
        var result = TypeText.Parse(plan.Sink.ResultType);
        var terminal = type.Method(result, plan.Sink.Kind.ToString() + plan.Links.Length)
            .Public().Static()
            .Attribute(LocationAttribute.Usage(plan.Sink.Location))
            .Parameter(FrameNames.Returned(plan.Links[plan.Links.Length - 1]), FrameNames.Source, "this");
        foreach (var (argument, name) in FrameArguments.Declared(plan.Sink))
        {
            terminal = terminal.Parameter(argument, name);
        }

        type = terminal.Body([.. Released(plan, root)]).End();
        return Kernel(type, plan, root);
    }

    private static IEnumerable<CsStatement> Released(CorePlan plan, FrameSource root)
    {
        var chain = Cs.Id(FrameNames.Chain);
        var carried = NodeFactory.As(FrameNames.CarrierType, Cs.Id(FrameNames.Source));
        var absent = Cs.Binary(CsOperator.Equal, chain, Cs.Literal(null));
        yield return Cs.Local(Cs.Nullable(FrameNames.CarrierType), FrameNames.Chain, carried);
        yield return Cs.If(absent, Cs.Body([.. Absent(plan, root)]));
        foreach (var (type, name, field) in Taken(plan, root))
        {
            yield return Cs.Local(type, name, NodeFactory.NullForgiving(FrameNames.Held(field)));
        }

        foreach (var field in Cleared(plan, root))
        {
            yield return FrameLinks.Set(field, NodeFactory.Default());
        }

        var home = Cs.Id(SlotStripes.Put + FrameNames.Stripe).Call();
        yield return SlotStripes.Release(home, chain);
        foreach (var statement in FrameArguments.Checks(plan.Sink))
        {
            yield return statement;
        }

        if (root.IsList && plan.Sink.Kind != TerminalKind.SequenceEqual && AnswersEmpty(plan)
            && CoreSinks.Of(plan.Sink.Kind) is not IRaisingSink)
        {
            var none = Cs.Binary(CsOperator.Equal, Cs.Id(CoreNames.Items).Member("Count"), Cs.Literal(0));
            yield return Cs.If(none, Cs.Body(Empty(plan)));
        }

        yield return Cs.Return(Cs.Id(CoreNames.Kernel).Call([.. Arguments(plan, root)]));
    }

    private static bool AnswersEmpty(CorePlan plan) =>
        plan.Links.All(node => node.OnEmptyArray == EmptyAnswer.AnswersEmpty);

    private static IEnumerable<CsStatement> Absent(CorePlan plan, FrameSource root) => root.Uncarried(
        AnswersEmpty(plan),
        FrameSource.Linq(TerminalForms.Method(plan.Sink.Kind), [.. Forwarded(plan.Sink)]),
        [.. FrameArguments.Checks(plan.Sink), Empty(plan)]);

    private static IEnumerable<CsExpression> Forwarded(SinkNode sink) =>
        FrameArguments.Values(sink).Prepend(Cs.Id(FrameNames.Source));

    private static CsStatement Empty(CorePlan plan) =>
        CoreSinks.Of(plan.Sink.Kind).Empty(plan.Sink, TypeText.Parse(plan.Element));

    private static IEnumerable<FrameValue> Argued(CorePlan plan) => plan.Links.SelectMany(FrameNames.Values);

    private static IEnumerable<(CsType Type, string Name, string Field)> Taken(CorePlan plan, FrameSource root) =>
        root.Held.Concat(Argued(plan)).Select(value => (value.Type, value.Local, value.Field));

    private static IEnumerable<string> Cleared(CorePlan plan, FrameSource root) =>
        root.Held.Concat(Argued(plan)).Where(value => value.Cleared).Select(value => value.Field);

    private static IEnumerable<CsExpression> Arguments(CorePlan plan, FrameSource root) =>
    [
        .. root.Passed.Select(passed => passed.Value),
        .. Argued(plan).Select(value => Cs.Id(value.Local)),
        .. FrameArguments.Values(plan.Sink),
    ];

    private static TypeBuilder<FileBuilder> Kernel(TypeBuilder<FileBuilder> type, CorePlan plan, FrameSource root)
    {
        var loop = FrameArguments.InTheLoop(root.Loop);
        var method = type.Method(TypeText.Parse(plan.Sink.ResultType), CoreNames.Kernel)
            .Private().Static()
            .Attribute(SiteBuilder.Impl("NoInlining"));
        (CsType Type, string Name)[] parameters =
        [
            .. root.Passed.Select(passed => (passed.Type, passed.Name)),
            .. Argued(plan).Select(value => (value.Type, value.Local)),
            .. FrameArguments.Declared(loop.Sink),
        ];
        foreach (var (taken, name) in parameters)
        {
            method = method.Parameter(taken, name);
        }

        return method.Body([.. KernelWriter.Body(loop)]).End();
    }
}
