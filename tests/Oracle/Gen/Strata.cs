namespace LinqLite.Oracle;

internal static class Strata
{
    public static Func<Shape, string> For(ChainFamily family) => family switch
    {
        ChainFamily.Length3 or ChainFamily.Length4 or ChainFamily.Length5 => ByReach,
        ChainFamily.Typed or ChainFamily.Cycle => ByElement,
        _ => throw new NotSupportedException("The family " + family + " is not sampled"),
    };

    private static string ByReach(Shape shape) => shape.Root + "/" + (shape.Accepted ? "accepted" : "refused");

    private static string ByElement(Shape shape) => shape.Root + "/" + shape.At(0).Name;
}
