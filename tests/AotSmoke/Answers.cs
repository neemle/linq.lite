// Chains that answer, over an array and over a list.
namespace AotSmoke;

internal static class Answers
{
    public static void Run(int[] array, List<int> list)
    {
        Func<int, bool> odd = x => Line.Call(x % 2 == 1);
        Func<int, int> triple = x => Line.Call(x * 3);

        Line.Chosen(() => array.Where(odd).Select(triple).Sum());
        Line.Chosen(() => list.Where(odd).Select(triple).Sum());
        Line.Chosen(() => string.Join(' ', array.Select(triple).Where(odd).ToList()));
        Line.Chosen(() => string.Join(' ', list.Where(odd).ToArray()));
        Line.Chosen(() => string.Join(' ', array.Where(odd).Select(triple).ToArray()));
        Line.Chosen(() => list.Where(odd).Count());
        Line.Chosen(() => array.Select(triple).Any(odd));
        Line.Chosen(() => list.Select(triple).All(odd));
        Line.Chosen(() => array.Where(odd).Contains(3));
        Line.Chosen(() => list.Select(triple).Aggregate(10, (sum, x) => Line.Call(sum + x)));
        Line.Chosen(() => array.Where(odd).Min());
        Line.Chosen(() => list.Select(triple).Max());
        Line.Chosen(() => list.Where(odd).FirstOrDefault());
        Line.Chosen(() => array.Where(odd).ElementAtOrDefault(1));
        Line.Literal(() => array.Select(triple).First());
        Line.Literal(() => list.Where(odd).Last());
    }
}
