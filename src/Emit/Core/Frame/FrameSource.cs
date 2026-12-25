using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// How a root is carried and what the loop is handed: a list goes as System.Linq's unit table says it is walked.
internal sealed record FrameSource(
    SourceKind Kind,
    CorePlan Loop,
    IReadOnlyList<FrameValue> Held,
    IReadOnlyList<(CsType Type, string Name, CsExpression Value)> Passed)
{
    public bool IsList => Kind == SourceKind.List;

    public bool IsGenerated => Kind is SourceKind.Range or SourceKind.Repeat;

    private bool HandsOnEmpty => Kind == SourceKind.Array;

    public static FrameSource Of(CorePlan plan)
    {
        var root = plan.First.Source;
        var type = CoreSources.Of(root.Kind).Type(root);
        var items = Cs.Id(CoreNames.Items);
        var sequence = new FrameValue(type, Cs.Nullable(type), CoreNames.Items, FrameCarrier.SourceField, true);
        return root.Kind switch
        {
            SourceKind.Array => new(root.Kind, plan, [sequence], [(type, CoreNames.Items, items)]),
            SourceKind.List => Listed(plan, sequence),
            _ => Generated(plan, type),
        };
    }

    public CsExpression Declines(CsExpression items) => Cs.Binary(
        CsOperator.OrElse,
        StandDown.On,
        IsList
            ? Cs.Binary(CsOperator.NotEqual, items.Member("GetType").Call(), NodeFactory.TypeOf(Held[0].Type))
            : Cs.Binary(CsOperator.Equal, items.Member("Length"), Cs.Literal(0)));

    public IEnumerable<CsStatement> Uncarried(CsStatement linq, params CsStatement[] answer) =>
        HandsOnEmpty ? [Cs.If(StandDown.On, Cs.Body(linq)), .. answer] : [linq];

    public static CsStatement Linq(string method, params CsExpression[] arguments) =>
        Cs.Return(ForeignList.Linq(method).Call(arguments));

    public static IEnumerable<CsTypeDeclaration> Declarations()
    {
        var type = Cs.Document(Emitter.Version).Class("Mode").Modifier("file").Static()
            .Property(Cs.Bool, "IsSizeOptimized")
            .Attribute(Cs.Attribute(
                Cs.Type("global::System.Diagnostics.CodeAnalysis.FeatureSwitchDefinitionAttribute"),
                Cs.AttributeArgument(Cs.Literal("System.Linq.Enumerable.IsSizeOptimized"))))
            .Internal().Static().Get().Initialize(StandDown.Read()).End();
        return [type.End().Build().Types[0]];
    }

    private static FrameSource Generated(CorePlan plan, CsType type)
    {
        var element = plan.First.Source.Kind == SourceKind.Repeat;
        FrameValue[] held =
        [
            new(type, type, CoreNames.Items, FrameCarrier.SourceField, element),
            new(Cs.Int, Cs.Int, SizedSource.Size, FrameCarrier.SizeField, false),
        ];
        return new(
            plan.First.Source.Kind,
            plan,
            held,
            [.. held.Select(value => (value.Type, value.Local, (CsExpression)Cs.Id(value.Local)))]);
    }

    private static FrameSource Listed(CorePlan plan, FrameValue list)
    {
        var view = View(plan, kind => CoreBarriers.Of(kind).Reads);
        var items = Cs.Id(CoreNames.Items);
        var span = Cs.Generic("global::System.ReadOnlySpan", TypeText.Parse(plan.First.Source.Element));
        IReadOnlyList<(CsType, string, CsExpression)> passed = view switch
        {
            SourceKind.Array => [(span, CoreNames.Items, ToListNames.Marshal("AsSpan").Call(items))],
            SourceKind.ListLike =>
                [(list.Type, CoreNames.Items, items), (Cs.Int, SizedSource.Size, items.Member("Count"))],
            _ => [(list.Type, CoreNames.Items, items)],
        };
        return new(SourceKind.List, Viewed(plan, view), [list], passed);
    }

    // The first segment alone reads the root: walked as System.Linq walks it for what ends that segment.
    internal static SourceKind View(CorePlan plan, Func<OperatorKind, TerminalKind> gathered)
    {
        var first = plan.First;
        var reader = first.Barrier is { } barrier ? gathered(barrier.Operator) : plan.Sink.Kind;
        var state = first.Stages.Aggregate(
            UnitTable.Start(RootKind.List),
            (before, node) => before.Next(node.Operator)!);
        return state.Walk(reader) switch
        {
            WalkForm.Enumerator => SourceKind.List,
            WalkForm.Index => SourceKind.ListLike,
            _ => SourceKind.Array,
        };
    }

    private static CorePlan Viewed(CorePlan plan, SourceKind view) => plan with
    {
        Segments = EquatableArray.From(plan.Segments.Select((segment, at) => at == 0
            ? segment with { Source = segment.Source with { Kind = view } }
            : segment)),
    };
}
