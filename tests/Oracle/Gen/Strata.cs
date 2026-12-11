using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class Strata
{
    public static Func<Shape, string> For(ChainFamily family) => family switch
    {
        ChainFamily.Length3 or ChainFamily.Length4 or ChainFamily.Length5 => ByReach,
        ChainFamily.Typed => ByElementAndPath,
        ChainFamily.Cycle => ByElement,
        _ => throw new NotSupportedException("The family " + family + " is not sampled"),
    };

    public static string PathKind(Shape shape) => shape.Terminal switch
    {
        TerminalKind.ToList => shape.Operators.Contains(OperatorKind.Where) ? "buffered" : "sized",
        _ => shape.Terminal.ToString(),
    };

    private static string ByReach(Shape shape) => shape.Root + "/" + (shape.Accepted ? "accepted" : "refused");

    private static string ByElement(Shape shape) => shape.Root + "/" + shape.At(0).Name;

    private static string ByElementAndPath(Shape shape) => ByElement(shape) + "/" + PathKind(shape);
}
