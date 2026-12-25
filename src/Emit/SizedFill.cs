using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A sized select fills in a static kernel of System.Linq's Fill shape, in every host: in the body the loop spills.
internal static class SizedFill
{
    private const string Suffix = "Fill";
    private const string ListedSuffix = "FillListed";
    private const string Index = "index";

    public static TypeBuilder<FileBuilder> AddTo(TypeBuilder<FileBuilder> type, ChainShape shape) =>
        Bodies(shape).SelectMany(Sized)
            .DistinctBy(sized => (Name(sized), sized.Plan.Root == RootKind.Listed))
            .Aggregate(type, Added);

    private static IEnumerable<ChainShape> Bodies(ChainShape shape)
    {
        var answering = ComposedTerminal.Source(shape) ?? shape.Relisted ?? shape;
        return shape.SortsAtRunTime
            ? [shape.Sorted(RootKind.Array), shape.Sorted(RootKind.List), answering]
            : [answering];
    }

    private static TypeBuilder<FileBuilder> Added(TypeBuilder<FileBuilder> type, ChainShape sized)
    {
        var method = type.Method(Cs.Type("void"), Name(sized)).Private().Static();
        foreach (var parameter in Generics(sized))
        {
            method = method.Generic(parameter);
        }

        foreach (var (taken, name) in SpanFill.Inputs(sized, Source(sized)))
        {
            method = method.Parameter(taken, name);
        }

        return method.Body(Kernel(sized)).End();
    }

    public static IEnumerable<CsStatement> Statements(
        ChainShape shape,
        CsExpression destination,
        IEnumerable<CsStatement> answer)
    {
        CsStatement[] answered = [.. answer];
        var kernel = InItsCarrier(shape) || !shape.IsGeneric
            ? Cs.Id(Name(shape))
            : NodeFactory.GenericName(Name(shape), Generics(shape).Select(Cs.TypeParameter));
        CsExpression[] passed =
        [
            Cs.Id(ChainShape.ItemsName),
            destination,
            .. SpanFill.Selectors(shape).Select(selector => Cs.Id(selector.Name)),
        ];
        return [Cs.Statement(kernel.Call(passed)), .. answered];
    }

    private static CsStatement Kernel(ChainShape shape)
    {
        var index = Cs.Id(Index);
        var read = NodeFactory.Index(Cs.Id(ChainShape.ItemsName), index);
        var body = new List<CsStatement>();
        var last = FusedLoop.Stages(shape, false, body);
        body.Add(SpanFill.Write(index, Cs.Id(last)));
        var item = Cs.Local(shape.Element(0), FusedLoop.Item, read);
        return SpanFill.Loop(Index, [Arithmetic.Next(index)], ReadOnce.Into(item, body));
    }

    private static IEnumerable<ChainShape> Sized(ChainShape shape) => EmptyOperand.Arms(shape)
        .SelectMany(DeadSkip.Leaves)
        .SelectMany(Emitted)
        .Select(leaf => Filled(leaf) ? leaf : Beside(leaf) is { } alone && Filled(alone) ? alone : null)
        .OfType<ChainShape>()
        .DistinctBy(Name);

    private static ChainShape[] Emitted(ChainShape leaf) => [leaf, SkippedWrapper.Trimmed(leaf)];

    private static ChainShape? Beside(ChainShape shape) =>
        shape.Emission is TerminalEmission.WrappedToArrayBuffered or TerminalEmission.WrappedToListCounted
            ? EmptyOperand.Alone(shape)
            : null;

    private static bool Filled(ChainShape shape) =>
        shape.Emission is TerminalEmission.FusedToArray or TerminalEmission.FusedToList
        && !shape.SizedByCells && !BufferedCollection.Needed(shape) && OrderedPlan.Of(shape) is null;

    private static CsType Source(ChainShape shape) => shape.OverGenerated || shape.Plan.Root == RootKind.Listed
        ? shape.Root
        : Cs.Generic("global::System.ReadOnlySpan", shape.Element(0));

    private static IEnumerable<string> Generics(ChainShape shape) =>
        InItsCarrier(shape) ? [] : shape.TerminalParameters;

    private static bool InItsCarrier(ChainShape shape) => shape.PerSite && !InTheInterceptors(shape);

    public static bool InTheInterceptors(ChainShape shape) => shape.NamesItsCarrier && !shape.ThroughInterface;

    // Before C# 14 an array converts to a ReadOnlySpan<T> and to an IList<T> alike, so the two are not overloads.
    private static string Name(ChainShape shape) =>
        shape.TerminalMethod + (shape.Plan.Root == RootKind.Listed ? ListedSuffix : Suffix);
}
