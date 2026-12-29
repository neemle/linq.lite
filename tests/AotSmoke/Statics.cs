// Chains written as static calls: in order, by name out of order, mixed with the extension form and under using static,
// where C# gives a bare name only to a method that is not an extension, such as Range.
using static System.Linq.Enumerable;

namespace AotSmoke;

internal static class Statics
{
    public static void Run(int[] array, List<int> list)
    {
        Func<int, bool> odd = x => Line.Call(x % 2 == 1);
        Func<int, int> triple = x => Line.Call(x * 3);

        Line.Chosen(() => Enumerable.Sum(Enumerable.Select(Enumerable.Where(array, odd), triple)));
        Line.Chosen(() => string.Join(
            ' ',
            Enumerable.ToList(Enumerable.Select(selector: triple, source: Enumerable.Where(list, odd)))));
        Line.Chosen(() => System.Linq.Enumerable.Count(predicate: odd, source: array.Select(triple)));
        Line.Chosen(() => Enumerable.Sum(Enumerable.Concat(second: list, first: array).Where(odd)));
        Line.Chosen(() => Enumerable.Sum(Enumerable.Select(Range(1, 5).ToArray(), triple)));
        Line.Chosen(() => Ordered(array, odd, triple));
        Line.Literal(() => Enumerable.First(Enumerable.Where(array, x => Line.Call(x > 9))));
        Line.Chosen(() => Enumerable.Count(Enumerable.Where((int[])null!, odd)));
        Line.Chosen(() => Enumerable.Count(Enumerable.Where(list, (Func<int, bool>)null!)));
        Line.Chosen(() => Enumerable.Sum(Enumerable.Select(selector: (Func<int, int>)null!, source: array)));
        Line.Chosen(() => Enumerable.Count(Enumerable.Concat(second: (int[])null!, first: array)));
    }

    private static string Ordered(int[] array, Func<int, bool> odd, Func<int, int> triple)
    {
        var order = new List<string>();

        T Said<T>(string name, T value)
        {
            order.Add(name);
            return value;
        }

        var count = Enumerable.Count(
            predicate: Said("last", odd),
            source: Enumerable.Select(selector: Said("selector", triple), source: Said("root", array)));
        return string.Join(' ', order) + " " + count;
    }
}
