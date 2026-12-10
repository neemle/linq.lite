using System.ComponentModel;

namespace Neemle.LinqLite;

[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class StageValues
{
    private readonly object?[] items;

    private StageValues(int capacity) => items = new object?[capacity];

    public static StageValues Create(int capacity) => new(capacity);

    public StageValues Put<T>(int index, T value)
    {
        items[index] = value;
        return this;
    }

    public StageValues NotNull(int index, string name)
    {
        ArgumentNullException.ThrowIfNull(items[index], name);
        return this;
    }

    public T Get<T>(int index) => (T)items[index]!;
}
