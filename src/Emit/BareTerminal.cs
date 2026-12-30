using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A terminal over the bare root keeps no carrier: its method checks the arguments and walks the source itself.
internal static class BareTerminal
{
    private const string Source = "source";

    private static readonly HashSet<TerminalKind> Counted =
    [
        TerminalKind.Count,
        TerminalKind.Any,
        TerminalKind.ToList,
        TerminalKind.ToArray,
        TerminalKind.Contains,
    ];

    private static readonly HashSet<TerminalKind> Exact = [TerminalKind.Single, TerminalKind.SingleOrDefault];

    public static bool Answers(ChainPlan plan) => plan.Collection is { } root
        && !TerminalForms.Builds(plan.Terminal.Kind)
        && !TerminalForms.CountsFromEnd(plan.Terminal)
        && (OwnTerminal.Answers(plan) || Walks(root, plan.Terminal.Kind));

    private static bool Walks(CollectionRoot root, TerminalKind kind) =>
        root.Walk == CollectionWalk.Grid
        || (!root.IsOpen && !Counted.Contains(kind) && (root.IsExact || !Exact.Contains(kind)));

    public static CsTypeDeclaration Interceptors(ChainShape shape, IReadOnlyList<ChainPlan> sites)
    {
        var type = Cs.Document(Emitter.Version).Class(Emitter.InterceptorClassName).Modifier("file").Static();
        for (var site = 0; site < sites.Count; site++)
        {
            var name = SiteBuilder.ThinName(shape.TerminalMethod, site);
            type = OpeningCall.AddTo(type, sites[site], site);
            type = AddSite(type, shape, name, sites[site].Terminal.Location);
        }

        type = shape.OwnFrame ? type : AddWalk(type, shape);
        return type.End().Build().Types[0];
    }

    private static TypeBuilder<FileBuilder> AddWalk(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        var apart = ThrownByTheCaller.Applies(shape);
        var walked = apart ? shape.HandingBackMissing() : shape;
        var method = TerminalBuilder.Signature(type, walked, walked.TerminalMethod);
        method = apart ? ThrownByTheCaller.Flagged(method) : method;
        return method.Body([.. Body(walked)]).End();
    }

    private static TypeBuilder<FileBuilder> AddSite(
        TypeBuilder<FileBuilder> type,
        ChainShape shape,
        string name,
        Location location)
    {
        var method = TerminalBuilder.Signature(type, shape, name).Attribute(LocationAttribute.Usage(location));
        if (shape.OwnFrame)
        {
            method = OverflowsOverImmutable(shape) ? method.Attribute(SiteBuilder.Inlined()) : method;
            return method.Body([.. Switched(shape), .. Body(shape)]).End();
        }

        CsExpression[] passed =
            [Cs.Id(Source), .. shape.Plan.Terminal.Arguments.Select(argument => Cs.Id(argument.Name))];
        var walk = Cs.Id(shape.TerminalMethod);
        CsStatement[] answered = ThrownByTheCaller.Applies(shape)
            ? ThrownByTheCaller.Called(shape, flag => walk.Call([.. passed, flag]))
            : [Cs.Return(walk.Call(passed))];
        return method.Attribute(SiteBuilder.Inlined()).Body([.. Switched(shape), .. answered]).End();
    }

    // A default ImmutableArray throws out of this walk: with no frame of its own, its caller is the next one.
    private static bool OverflowsOverImmutable(ChainShape shape) =>
        shape.Plan.Collection!.Walk == CollectionWalk.Immutable && TerminalForms.Overflows(shape.Plan.Terminal.Kind);

    private static IEnumerable<CsStatement> Switched(ChainShape shape) => shape.SizeOptimised.ReadsTheSwitch
        ? [Cs.If(StandDown.On, Cs.Body(StandDown.Delegated(shape, Sourced(shape))))]
        : [];

    private static IEnumerable<CsStatement> Leaving(ChainShape shape) => shape.Plan.Root == RootKind.List
        ?
        [
            Cs.If(
                Cs.Binary(
                    CsOperator.NotEqual,
                    Cs.Id(Source).Member("GetType").Call(),
                    NodeFactory.TypeOf(shape.Root)),
                Cs.Body(StandDown.Returned(shape))),
        ]
        : [];

    private static IEnumerable<CsStatement> Body(ChainShape shape) =>
    [
        Sourced(shape),
        .. shape.CheckedArguments.Select(argument => ArgumentChecks.Rejected(argument.Name)),
        .. Leaving(shape),
        RunTimeRoot.Held(shape, shape.FromSource(Cs.Id(Source))),
        .. Handback.Bare(shape),
        .. RunTimeRoot.Choosing(
            shape, StoredTerminal.Answers(shape.Plan) ? StoredTerminal.Statements : OwnTerminal.Statements),
    ];

    private static CsStatement Sourced(ChainShape shape) => shape.Plan.Terminal.Kind == TerminalKind.SequenceEqual
        ? ArgumentChecks.Named(Source, "first")
        : ArgumentChecks.Rejected(Source);
}
