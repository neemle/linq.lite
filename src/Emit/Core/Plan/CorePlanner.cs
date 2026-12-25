using System.Linq;

namespace LinqLite.Emit.Core;

// The adapter from the chain plan; null leaves the chain to the old emitter. A root is taken once its source exists.
internal static class CorePlanner
{
    public static CorePlan? Of(ChainPlan plan)
    {
        if (!Closed(plan) || !plan.Stages.All(Taken) || !Ends(plan.Terminal))
        {
            return null;
        }

        var segment = new PlanSegment(new SourceNode(Source(plan.Root)!.Value, plan.ElementType), Stages(plan));
        var terminal = plan.Terminal;
        return new CorePlan(
            [segment],
            new SinkNode(terminal.Kind, terminal.ResultType, terminal.Location, terminal.Arguments));
    }

    private static SourceKind? Source(RootKind root) => root switch
    {
        RootKind.Array => SourceKind.Array,
        RootKind.List => SourceKind.List,
        _ => null,
    };

    private static bool Closed(ChainPlan plan) => plan is
    {
        Core: true,
        Language: LanguageForm.Current,
        Collection: null,
        Opening: null,
        RootLocation: null,
        Unwritten: null,
        ThroughSequence: false,
    }
        && Source(plan.Root) is { } source && CoreSources.Has(source)
        && plan.TypeParameters.Length == 0 && plan.Stages.Length > 0 && !PointerElements.In(plan);

    private static bool Taken(Stage stage) => CoreStages.Has(stage.Operator)
        && stage is
        {
            ArgumentKind: ArgumentKind.Delegate,
            Origin: null,
            Viewed: false,
            Consumed: null,
            Upcast: false,
            OverArray: false,
            ErasedKey: false,
            Location.Kind: SiteKind.Call,
        }
        && stage.Rest.Length == 0 && InterfaceName.Fits(stage.ResultElementType);

    private static bool Ends(Terminal terminal) => CoreSinks.Has(terminal.Kind)
        && terminal is { Viewed: false, SourceElement: null, Location.Kind: SiteKind.Call }
        && terminal.Arguments.Length == 0;

    private static EquatableArray<StageNode> Stages(ChainPlan plan) => EquatableArray.From(plan.Stages.Select(
        (stage, link) => new StageNode(
            link,
            stage.Operator,
            link == 0 ? plan.ElementType : plan.Stages[link - 1].ResultElementType,
            stage.ResultElementType,
            new LambdaBinding(stage.ArgumentType, stage.ParamName ?? Named(stage.Operator)),
            stage.Location)));

    private static string Named(OperatorKind kind) => OperatorTraits.Filters(kind) ? "predicate" : "selector";
}
