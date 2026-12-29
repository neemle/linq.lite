using System;
using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit.Core;

// The adapter from the chain plan. A chain is taken where every role it needs exists; else the refusal names why.
internal static class CorePlanner
{
    public static CorePlan? Of(ChainPlan plan)
    {
        if (Refusal(plan) is not null)
        {
            return null;
        }

        var terminal = plan.Terminal;
        return new CorePlan(
            Segments(plan, Source(plan)!.Value, CoreBarriers.Has),
            new SinkNode(terminal.Kind, terminal.ResultType, terminal.Location, terminal.Arguments));
    }

    public static CoreRefusal? Refusal(ChainPlan plan) =>
        Site(plan) ?? Root(plan) ?? Links(plan) ?? End(plan);

    internal static EquatableArray<PlanSegment> Segments(
        ChainPlan plan,
        SourceKind kind,
        Func<OperatorKind, bool> bars)
    {
        var (elided, fromEnd) = UnitReading.Of(plan) ?? ([], false);
        var back = fromEnd || CoreWindows.Backward(plan.Stages, plan.Terminal.Kind);
        var read = (Window: CoreWindows.Folded(plan.Stages), Elided: elided, FromEnd: back);
        var source = new SourceNode(kind, plan.ElementType, plan.RootLocation, plan.Collection);
        var element = plan.ElementType;
        var first = 0;
        List<PlanSegment> segments = [];
        List<StageNode> stages = [];
        for (var link = 0; link < plan.Stages.Length; link++)
        {
            var stage = plan.Stages[link];
            var output = stage.ResultElementType;
            if (bars(stage.Operator))
            {
                var barrier = LinkFacts.Barrier(link, stage, element);
                segments.Add(Segment(source, stages, barrier, read, first..(link + 1)));
                source = new SourceNode(SourceKind.Buffer, output);
                stages = [];
                first = link + 1;
            }
            else
            {
                stages.Add(LinkFacts.Stage(link, stage, element));
            }

            element = output;
        }

        segments.Add(Segment(source, stages, null, read, first..plan.Stages.Length));
        return EquatableArray.From(segments);
    }

    private static PlanSegment Segment(
        SourceNode source,
        List<StageNode> stages,
        BarrierNode? barrier,
        (int[] Window, int[] Elided, bool FromEnd) read,
        Range links)
    {
        return new PlanSegment(
            source,
            EquatableArray.From(stages),
            barrier,
            EquatableArray.From(read.Window.Where(Within)),
            EquatableArray.From(read.Elided.Where(Within)),
            read.FromEnd && barrier is null);

        bool Within(int link) => link >= links.Start.Value && link < links.End.Value;
    }

    private static SourceKind? Source(ChainPlan plan) => (plan.Root, plan.Collection) switch
    {
        (RootKind.Array, null) => SourceKind.Array,
        (RootKind.List, null) => SourceKind.List,
        (RootKind.Listed, not null) => SourceKind.ListLike,
        (RootKind.Range, null) => SourceKind.Range,
        (RootKind.Repeat, null) => SourceKind.Repeat,
        (RootKind.Collection, not null) => plan.ThroughSequence ? SourceKind.Enumerable : SourceKind.Collection,
        _ => null,
    };

    private static CoreRefusal? Site(ChainPlan plan) => plan switch
    {
        { Core: false } => CoreRefusal.SwitchedOff,
        { Language: not LanguageForm.Current } => CoreRefusal.OlderLanguage,
        { TypeParameters.Length: > 0 } => CoreRefusal.OpenSite,
        { Unwritten: not null } => CoreRefusal.UnwrittenType,
        _ => PointerElements.In(plan) ? CoreRefusal.PointerElement : null,
    };

    private static CoreRefusal? Root(ChainPlan plan) =>
        plan.Opening is not null ? CoreRefusal.OpenedRoot
        : Source(plan) is not { } source ? CoreRefusal.UnmappedRoot
        : CoreSources.Has(source) ? null
        : CoreRefusal.NoSource;

    private static CoreRefusal? Links(ChainPlan plan) => plan.Stages.Length == 0
        ? CoreRefusal.NoLink
        : plan.Stages.Select(Link).FirstOrDefault(refusal => refusal is not null)
            ?? Unrowed(plan) ?? WindowRefusals.Of(plan);

    private static CoreRefusal? Unrowed(ChainPlan plan) =>
        UnitReading.Of(plan) is null ? (CoreRefusal?)CoreRefusal.NoUnitRow : null;

    private static CoreRefusal? Link(Stage stage) =>
        stage.Location.Kind != SiteKind.Call ? CoreRefusal.QueryClause : Role(stage) ?? Form(stage);

    private static CoreRefusal? Role(Stage stage) =>
        CoreBarriers.Has(stage.Operator) || CoreStages.Has(stage.Operator) || CoreWindows.Folds(stage.Operator)
            ? null
            : CoreRefusal.NoLinkRole;

    private static CoreRefusal? Form(Stage stage) => stage.Origin is not null
        ? CoreRefusal.CountedFromEnd
        : Argued(stage) ?? Read(stage)
            ?? (InterfaceName.Fits(stage.ResultElementType) ? null : CoreRefusal.NameTooLong);

    private static CoreRefusal? Argued(Stage stage) =>
        LinkFacts.Taken(stage) ? null : (CoreRefusal?)CoreRefusal.LinkArgument;

    private static CoreRefusal? Read(Stage stage) => stage switch
    {
        { Viewed: true } or { Consumed: not null } or { Upcast: true } => CoreRefusal.WiderRead,
        { OverArray: true } => CoreRefusal.ArrayOverload,
        { ErasedKey: true } => CoreRefusal.ErasedKey,
        _ => null,
    };

    private static CoreRefusal? End(ChainPlan plan) => Spelled(plan.Terminal) ?? plan.Terminal switch
    {
        { SourceElement: { } read } when read != Last(plan) => CoreRefusal.SourceElement,
        var terminal when Paired(terminal) => CoreRefusal.PairSource,
        var terminal => CoreSinks.Has(terminal.Kind) ? null : CoreRefusal.NoSink,
    };

    private static CoreRefusal? Spelled(Terminal terminal) =>
        terminal.Location.Kind != SiteKind.Call ? CoreRefusal.QueryClause
        : terminal.Viewed ? CoreRefusal.WiderRead
        : TerminalForms.CountsFromEnd(terminal) ? CoreRefusal.CountedFromEnd
        : null;

    private static string Last(ChainPlan plan) => plan.Stages[plan.Stages.Length - 1].ResultElementType;

    private static bool Paired(Terminal terminal) => TerminalForms.Keys(terminal.Kind)
        && (terminal.Arguments.Length == 0 || terminal.Arguments[0].Name == "comparer");

}
