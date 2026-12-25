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

    // An empty array is handed on and answered here; any other root without a carrier is System.Linq's.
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

    // Under System.Linq's size switch the chain is System.Linq's own, as for a class derived from List<T>.
    public CsExpression Declines(CsExpression items) => Cs.Binary(
        CsOperator.OrElse,
        StandDown.On,
        IsList
            ? Cs.Binary(CsOperator.NotEqual, items.Member("GetType").Call(), NodeFactory.TypeOf(Held[0].Type))
            : Cs.Binary(CsOperator.Equal, items.Member("Length"), Cs.Literal(0)));

    // What a link or terminal does without a carrier: System.Linq's call, or the answer over the empty array.
    public IEnumerable<CsStatement> Uncarried(CsStatement linq, params CsStatement[] answer) =>
        HandsOnEmpty ? [Cs.If(StandDown.On, Cs.Body(linq)), .. answer] : [linq];

    // What a call returns when the chain is System.Linq's: the same call, made from generated code.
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
        var view = View(plan);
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

    private static SourceKind View(CorePlan plan) => plan.Stages
        .Aggregate(UnitTable.Start(RootKind.List), (state, node) => state.Next(node.Operator)!)
        .Walk(plan.Sink.Kind) switch
    {
        WalkForm.Enumerator => SourceKind.List,
        WalkForm.Index => SourceKind.ListLike,
        _ => SourceKind.Array,
    };

    private static CorePlan Viewed(CorePlan plan, SourceKind view) => plan with
    {
        Segments = EquatableArray.From(plan.Segments.Select((segment, at) => at == 0
            ? segment with { Source = segment.Source with { Kind = view } }
            : segment)),
    };
}
