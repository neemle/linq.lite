using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A List<T> subclass under one Append, Prepend or Concat takes the chain planned over a derived class: by its calls.
internal sealed record ForeignTwin(CsExpression Link, CsExpression Terminal, CsType Carrier, Values<CsNode> Types)
{
    private const string Suffix = "F";

    private const string Linked = "twin-link";

    private const string Ended = "twin-terminal";

    private const string Named = "Subclass";

    public static ForeignTwin? Of(ChainShape shape, string scope)
    {
        if (!Applies(shape))
        {
            return null;
        }

        var plan = Planned(shape.Plan);
        if (Core.CoreEmitter.Renders([plan]) || !Emitter.Check(plan).Accepted)
        {
            return null;
        }

        var twin = Emitter.ShapeOf(plan);
        var space = "global::" + Emitter.GeneratedNamespace + "." + scope + Suffix + ".";
        var type = NodeFactory.TypeReference(Cs.Type(space + Emitter.InterceptorClassName));
        return new ForeignTwin(
            type.Member(SiteBuilder.ThinName(twin.Method(0), 0)),
            type.Member(SiteBuilder.ThinName(twin.TerminalMethod, 0)),
            Cs.Type(space + ChainShape.CarrierName),
            Declared(shape, plan, scope));
    }

    // Before the System.Linq call of a terminal: a carrier of the twin has no enumerator of its own.
    public CsStatement Answered(ChainShape shape, CsExpression source) => Cs.If(
        Cs.Binary(CsOperator.NotEqual, NodeFactory.As(Carrier, source), Cs.Literal(null)),
        Cs.Body(Cs.Return(Terminal.Call(
            [source, .. shape.Plan.Terminal.Arguments.Select(argument => Cs.Id(argument.Name))]))));

    // Left as before: a counted chain, a longer one, a generic one; a terminal the twin walks deeper.
    private static bool Applies(ChainShape shape) => shape
        is { Upstream: null, IsGeneric: false, PerSite: false, TakesReturned: false, LeavesAtTheLink: true }
        && !ForeignList.Counts(shape)
        && Held(shape.Plan) && Ends(shape.Plan.Terminal);

    private static bool Held(ChainPlan plan) => plan
        is { Stages.Length: 1, Language: LanguageForm.Current, TypeParameters.Length: 0, Opening: null }
        && plan.RootLocation is null && Adds(plan.Stages[0])
        && plan.Root is RootKind.Array or RootKind.List or RootKind.Listed or RootKind.Collection
        && (plan.Root == RootKind.List || plan.Stages[0].OperandRoot == RootKind.List);

    // First and Last throw three frames deeper through the twin; a lambda terminal walks in its interceptor already.
    private static bool Ends(Terminal terminal) => terminal.Location.Kind == SiteKind.Call
        && !TerminalForms.OwnFrame(terminal.Kind) && terminal.Kind is not (TerminalKind.First or TerminalKind.Last);

    // A generated operand or root has an interceptor of its own, which a twin would declare a second time.
    private static bool Adds(Stage stage) => stage.OperandLocation is null && stage
        is { Consumed: null, Viewed: false, Upcast: false, Origin: null, Location.Kind: SiteKind.Call }
        && stage.Operator is OperatorKind.Append or OperatorKind.Prepend or OperatorKind.Concat;

    private static ChainPlan Planned(ChainPlan plan)
    {
        var stage = Read(plan.Stages[0]) with { Location = plan.Stages[0].Location with { Data = Linked } };
        var listed = plan.Root == RootKind.List;
        return plan with
        {
            Marker = Named,
            Root = listed ? RootKind.Listed : plan.Root,
            Collection = listed ? CollectionRoot.DerivedList : plan.Collection,
            Stages = [stage],
            Terminal = plan.Terminal with { Location = plan.Terminal.Location with { Data = Ended } },
        };
    }

    // A list operand is read as the sequence it was passed as, never an iterator of System.Linq.
    private static Stage Read(Stage stage) => stage.OperandRoot != RootKind.List
        ? stage
        : stage with
        {
            OperandRoot = RootKind.Collection,
            OperandShape = OperandShape.Closed,
            ArgumentType = "global::System.Collections.Generic.IEnumerable<" + stage.ResultElementType + ">",
        };

    // Called by name, so without locations; not forced inline, so the callers' own walks are compiled as before.
    private static Values<CsNode> Declared(ChainShape shape, ChainPlan plan, string scope)
    {
        CsAttribute[] located =
        [
            LocationAttribute.Usage(plan.Stages[0].Location),
            LocationAttribute.Usage(plan.Terminal.Location),
        ];
        var spaces = Emitter.Emit([plan], scope + Suffix).Items.OfType<CsNamespace>()
            .Where(space => space.Name != LocationAttribute.Namespace)
            .Select(space => space with { Items = Unlocated(space, located) });
        if (shape.SizeOptimised.ReadsTheSwitch)
        {
            spaces = spaces.Select(space => space with { Items = Switched(space.Items, scope) });
        }

        return new Values<CsNode>([.. spaces]);
    }

    // One switch property a file and a site, which the trimmer substitutes: the twin reads the primary's.
    private static Values<CsNode> Switched(Values<CsNode> items, string scope) => new(
    [
        new CsUsing(
            "global::" + Emitter.GeneratedNamespace + "." + scope + "." + StandDown.TypeName,
            StandDown.TypeName,
            false,
            false),
        .. items.Where(item => item is not CsTypeDeclaration { Name: StandDown.TypeName }),
    ]);

    private static Values<CsNode> Unlocated(CsNamespace space, CsAttribute[] located) => new(
    [
        .. space.Items.Select(item => item is CsTypeDeclaration { Name: Emitter.InterceptorClassName } type
            ? type with { Members = new Values<CsMember>([.. type.Members.Select(one => Bare(one, located))]) }
            : item),
    ]);

    private static CsMember Bare(CsMember member, CsAttribute[] located) =>
        member is CsMethod method && method.Attributes.Any(located.Contains)
            ? method with
            {
                Attributes = new Values<CsAttribute>(
                [
                    .. method.Attributes.Where(one => !located.Contains(one) && !one.Equals(SiteBuilder.Inlined())),
                ]),
            }
            : member;
}
