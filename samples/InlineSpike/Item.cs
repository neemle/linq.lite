namespace InlineSpike;

internal sealed class Item(int key, int value)
{
    public int Key { get; } = key;

    public int Value { get; } = value;
}
