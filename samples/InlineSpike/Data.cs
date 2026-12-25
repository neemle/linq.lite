namespace InlineSpike;

internal sealed class Data
{
    public Data(int size)
    {
        Numbers = new int[size];
        Listed = new List<int>(size);
        Items = new Item[size];
        for (var at = 0; at < size; at++)
        {
            var number = at * 7 % 1000;
            Numbers[at] = number;
            Listed.Add(number);
            Items[at] = new Item(at % 11, number);
        }
    }

    public int[] Numbers { get; }

    public List<int> Listed { get; }

    public Item[] Items { get; }
}
