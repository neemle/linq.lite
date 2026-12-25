using LinqLite.Emit;
using Neemle.LinqLite.Tools;

namespace LinqLite.Oracle;

// The side table of the program: each chain method with its cell, in the order and by the names ProgramWriter gives.
internal static class ChainListing
{
    public static IReadOnlyList<ListedChain> Of(IReadOnlyList<ChainSpec> chains) =>
    [
        .. ChainGroups.From(chains)
            .GroupBy(group => group.Class)
            .SelectMany(written => written.SelectMany((group, index) =>
                Listed(ProgramWriter.TypeName(written.Key), ProgramWriter.MethodName(index), group.First))),
    ];

    private static IEnumerable<ListedChain> Listed(string type, string method, ChainSpec chain)
    {
        var label = chain.Family + " " + chain.Shape.Key;
        yield return Of(type, method, chain.Shape, label);
        if (chain.Shape.Inner is { } inner)
        {
            yield return Of(type, Scenarios.HelperName(method), inner, label + ", the inner chain");
        }
    }

    private static ListedChain Of(string type, string method, Shape shape, string label)
    {
        var layout = shape.At(0).Reference ? ChainLayout.ClosedReference : ChainLayout.ClosedValue;
        var cell = new Cell(shape.Terminal.ToString(), new CellShape(shape.Root.ToString(), layout));
        return new ListedChain(new ChainEntry(type, method), cell, shape.Accepted, label);
    }
}
