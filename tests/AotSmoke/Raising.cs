// The raising terminals: empty sources, a second element, an index outside, null arguments and an overflow.
namespace AotSmoke;

internal static class Raising
{
    public static void Run(int[] array, List<int> list)
    {
        int[] none = [];
        List<int> empty = [];
        Func<int, bool> all = x => Line.Call(x > 0);
        Func<int, bool> never = x => Line.Call(x < 0);
        Func<int, int> same = x => Line.Call(x);
        Func<int, int, int> add = (sum, x) => Line.Call(sum + x);

        Line.Literal(() => none.Where(all).First());
        Line.Literal(() => list.Select(same).Last(never));
        Line.Literal(() => array.Where(never).Single());
        Line.Literal(() => list.Where(all).Single());
        Line.Literal(() => array.Select(same).Single(all));
        Line.Literal(() => list.Where(all).SingleOrDefault());
        Line.Literal(() => none.Select(same).ElementAt(0));

        Line.Chosen(() => empty.Select(same).ElementAt(0));
        Line.Chosen(() => array.Where(all).ElementAt(-1));
        Line.Chosen(() => list.Select(same).ElementAt(9));
        Line.Chosen(() => none.Select(same).Min());
        Line.Chosen(() => empty.Where(all).Max());
        Line.Chosen(() => none.Where(all).Aggregate(add));
        Line.Chosen(() => list.Where(never).Aggregate(add));
        Line.Chosen(() => new[] { int.MaxValue, 1 }.Where(all).Sum());
        Line.Chosen(() => ((int[])null!).Where(all).First());
        Line.Chosen(() => ((List<int>)null!).Select(same).Sum());
        Line.Chosen(() => array.Where((Func<int, bool>)null!).Count());
        Line.Chosen(() => list.Select((Func<int, int>)null!).ToList());
        Line.Chosen(() => array.Where(all).First((Func<int, bool>)null!));
    }
}
