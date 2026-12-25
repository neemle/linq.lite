using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// The interceptor empties the carrier and gives it back; the loop runs in a method that holds nothing else.
internal static class FrameTerminal
{
    public static TypeBuilder<FileBuilder> AddTo(TypeBuilder<FileBuilder> type, CorePlan plan, CsType source)
    {
        var result = TypeText.Parse(plan.Sink.ResultType);
        var terminal = type.Method(result, plan.Sink.Kind.ToString() + plan.Stages.Length)
            .Public().Static()
            .Attribute(LocationAttribute.Usage(plan.Sink.Location))
            .Parameter(FrameNames.Sequence(plan.Element), FrameNames.Source, "this");
        type = terminal.Body([.. Released(plan, source)]).End();
        return Kernel(type, plan, source);
    }

    private static IEnumerable<CsStatement> Released(CorePlan plan, CsType source)
    {
        var sink = CoreSinks.Of(plan.Sink.Kind);
        var chain = Cs.Id(FrameNames.Chain);
        var carried = NodeFactory.As(FrameNames.CarrierType, Cs.Id(FrameNames.Source));
        var absent = Cs.Binary(CsOperator.Equal, chain, Cs.Literal(null));
        yield return Cs.Local(Cs.Nullable(FrameNames.CarrierType), FrameNames.Chain, carried);
        yield return Cs.If(absent, Cs.Body(sink.Empty(plan.Sink, TypeText.Parse(plan.Element))));
        foreach (var (type, name, field) in Taken(plan, source))
        {
            yield return Cs.Local(type, name, NodeFactory.NullForgiving(FrameNames.Held(field)));
        }

        foreach (var (_, _, field) in Taken(plan, source))
        {
            yield return Cs.Statement(Cs.Assign(FrameNames.Held(field), Cs.Literal(null)));
        }

        var home = Cs.Id(SlotStripes.Put + FrameNames.Stripe).Call();
        yield return SlotStripes.Release(home, chain);
        var passed = Taken(plan, source).Select(taken => Cs.Id(taken.Name)).ToArray();
        yield return Cs.Return(Cs.Id(CoreNames.Kernel).Call(passed));
    }

    private static IEnumerable<(CsType Type, string Name, string Field)> Taken(CorePlan plan, CsType source) =>
        plan.Stages
            .Select(node => (TypeText.Parse(node.Lambda.DelegateType), node.Local, FrameNames.Field(node)))
            .Prepend((source, CoreNames.Items, FrameCarrier.SourceField));

    private static TypeBuilder<FileBuilder> Kernel(TypeBuilder<FileBuilder> type, CorePlan plan, CsType source)
    {
        var method = type.Method(TypeText.Parse(plan.Sink.ResultType), CoreNames.Kernel)
            .Private().Static()
            .Attribute(SiteBuilder.Impl("NoInlining"));
        foreach (var (taken, name, _) in Taken(plan, source))
        {
            method = method.Parameter(taken, name);
        }

        return method.Body([.. KernelWriter.Body(plan)]).End();
    }
}
