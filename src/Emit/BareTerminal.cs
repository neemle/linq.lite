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

    // What the reference builds, compares or reads from the end over a bare collection stays its own call.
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

        type = shape.OwnFrame
            ? type
            : TerminalBuilder.Signature(type, shape, shape.TerminalMethod).Body([.. Body(shape)]).End();
        return type.End().Build().Types[0];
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
            return method.Body([.. Switched(shape), .. Body(shape)]).End();
        }

        CsExpression[] passed =
            [Cs.Id(Source), .. shape.Plan.Terminal.Arguments.Select(argument => Cs.Id(argument.Name))];
        return method.Attribute(SiteBuilder.Inlined())
            .Body([.. Switched(shape), Cs.Return(Cs.Id(shape.TerminalMethod).Call(passed))])
            .End();
    }

    private static IEnumerable<CsStatement> Switched(ChainShape shape) =>
        shape.SizeOptimised.ReadsTheSwitch ? [StandDown.Terminal(shape)] : [];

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
        .. Leaving(shape),
        .. shape.CheckedArguments.Select(argument => ArgumentChecks.Rejected(argument.Name)),
        RunTimeRoot.Held(shape, shape.FromSource(Cs.Id(Source))),
        .. Handback.Bare(shape),
        .. RunTimeRoot.Choosing(
            shape, StoredTerminal.Answers(shape.Plan) ? StoredTerminal.Statements : OwnTerminal.Statements),
    ];

    // SequenceEqual names its first sequence in the exception, whatever the generated method calls it.
    private static CsStatement Sourced(ChainShape shape) => shape.Plan.Terminal.Kind == TerminalKind.SequenceEqual
        ? Cs.If(
            Cs.Binary(CsOperator.Equal, Cs.Id(Source), Cs.Literal(null)),
            Cs.Body(Cs.Throw(NodeFactory.New(Cs.Type("ArgumentNullException"), Cs.Literal("first")))))
        : ArgumentChecks.Rejected(Source);
}
