namespace Strict;

// The same chains written over type parameters, so that the site is generic.
internal static class Generics
{
    private static readonly Func<int, bool> Keep = x => x % 3 != 0;

    private static readonly Func<int, int> Twice = x => x * 2;

    private static readonly Func<string, bool> Long = s => s.Length > 1;

    public static Shape[] All() =>
    [
        new(nameof(GenericArrayWhereCount), d => GenericArrayWhereCount(d.Ints, Keep)),
        new(nameof(GenericListWhereCount), d => GenericListWhereCount(d.List, Keep)),
        new(nameof(GenericStringWhereCount), d => GenericStringWhereCount(d.Strings, Long)),
        new(nameof(GenericListSelectToList), d => GenericListSelectToList(d.List, Twice)),
        new(nameof(GenericArrayWhereSelectToArray), d => GenericArrayWhereSelectToArray(d.Ints, Keep, Twice)),
        new(nameof(GenericArrayFirstOrDefault), d => GenericArrayFirstOrDefault(d.Ints, Keep)),
    ];

    private static long GenericArrayWhereCount<T>(T[] items, Func<T, bool> keep) => items.Where(keep).Count();

    private static long GenericListWhereCount<T>(List<T> items, Func<T, bool> keep) => items.Where(keep).Count();

    private static long GenericStringWhereCount<T>(T[] items, Func<T, bool> keep) => items.Where(keep).Count();

    private static long GenericListSelectToList<T>(List<T> items, Func<T, T> map) => items.Select(map).ToList().Count;

    private static long GenericArrayWhereSelectToArray<T>(T[] items, Func<T, bool> keep, Func<T, T> map) =>
        items.Where(keep).Select(map).ToArray().Length;

    private static long GenericArrayFirstOrDefault<T>(T[] items, Func<T, bool> keep) =>
        items.FirstOrDefault(keep) is null ? 0 : 1;
}
