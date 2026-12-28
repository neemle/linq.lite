// Chains written as static calls: in order, by name out of order, mixed with the extension form and by using static.
using static System.Linq.Enumerable;

namespace AotSmoke;

internal static class Statics
{
    public static void Run(int[] array, List<int> list)
    {
        Func<int, bool> odd = x => Line.Call(x % 2 == 1);
        Func<int, int> triple = x => Line.Call(x * 3);

        Line.Chosen(() => Enumerable.Sum(Enumerable.Select(Enumerable.Where(array, odd), triple)));
        Line.Chosen(() => string.Join(' ', ToList(Select(selector: triple, source: Where(list, odd)))));
        Line.Chosen(() => System.Linq.Enumerable.Count(predicate: odd, source: array.Select(triple)));
        Line.Chosen(() => Sum(Concat(second: list, first: array).Where(odd)));
        Line.Chosen(() => Ordered(array, odd, triple));
        Line.Literal(() => First(Where(array, x => Line.Call(x > 9))));
        Line.Chosen(() => Count(Where((int[])null!, odd)));
        Line.Chosen(() => Count(Where(list, (Func<int, bool>)null!)));
        Line.Chosen(() => Sum(Select(selector: (Func<int, int>)null!, source: array)));
        Line.Chosen(() => Count(Concat(second: (int[])null!, first: array)));
    }

    private static string Ordered(int[] array, Func<int, bool> odd, Func<int, int> triple)
    {
        var order = new List<string>();

        T Said<T>(string name, T value)
        {
            order.Add(name);
            return value;
        }

        var count = Count(
            predicate: Said("last", odd),
            source: Select(selector: Said("selector", triple), source: Said("root", array)));
        return string.Join(' ', order) + " " + count;
    }
}
