// One call site of a shape of its own: its element is a type of the class, so no two sites share a carrier.
internal static class Site0
{
    public static int Run(int[] items) => items.Select(x => new Item(x)).Where(x => x.Value > 2).Count();

    internal readonly struct Item(int value)
    {
        public int Value => value;
    }
}
