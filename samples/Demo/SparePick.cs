static class SparePick<T> where T : class, new()
{
    public static readonly T Value = new();

    public static readonly Func<int, T> Of = _ => Value;
}
