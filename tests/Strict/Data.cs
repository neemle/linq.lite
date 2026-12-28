namespace Strict;

// The sources of one length. Values are mixed, so that a sort and a set have work to do.
internal sealed class Data
{
    private Data(int length)
    {
        Ints = new int[length];
        for (var i = 0; i < length; i++)
        {
            Ints[i] = (int)((i * 7919L + 13) % 10007);
        }

        Same = [.. Ints];
        List = [.. Ints];
        Strings = Array.ConvertAll(Ints, x => new string('a', x % 5));
        Items = Array.ConvertAll(Ints, x => new Item(x % 10, x));
        ItemList = [.. Items];
        Inner = [.. Items.AsSpan(0, Math.Min(10, length))];
        Nullables = Array.ConvertAll(Ints, x => x % 4 == 0 ? (int?)null : x);
        Larges = Array.ConvertAll(Ints, x => new Large(x, x + 1, x + 2, x + 3));
        Set = new LinkedList<int>(Ints);
    }

    public int[] Ints { get; }

    public int[] Same { get; }

    public List<int> List { get; }

    public string[] Strings { get; }

    public Item[] Items { get; }

    public List<Item> ItemList { get; }

    // The short side of the joins.
    public List<Item> Inner { get; }

    public int?[] Nullables { get; }

    public Large[] Larges { get; }

    public ICollection<int> Set { get; }

    public IEnumerable<int> Lazy => Walk(Ints);

    public static Data Of(int length) => new(length);

    private static IEnumerable<int> Walk(int[] values)
    {
        foreach (var value in values)
        {
            yield return value;
        }
    }
}
