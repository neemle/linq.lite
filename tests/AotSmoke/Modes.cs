// Chains whose lambda calls differ between the two System.Linq: partitions, and a selector a length can leave out.
namespace AotSmoke;

internal static class Modes
{
    public static void Run(int[] array, List<int> list)
    {
        Func<int, bool> odd = x => Line.Call(x % 2 == 1);
        Func<int, int> triple = x => Line.Call(x * 3);
        Func<int, int> fails = x => Line.Call(x) > 0 ? throw new InvalidOperationException("armed") : x;

        Line.Chosen(() => string.Join(' ', list.Select(triple).Skip(-1).Select(triple).Skip(3).ToArray()));
        Line.Chosen(() => string.Join(' ', array.Select(triple).Skip(2).Take(2).ToList()));
        Line.Chosen(() => string.Join(' ', array.Where(odd).Skip(1).Take(2).ToList()));
        Line.Chosen(() => list.Skip(1).Take(3).Select(triple).Sum());
        Line.Chosen(() => list.Select(triple).Skip(1).Count());
        Line.Chosen(() => list.Select(triple).Last());
        Line.Chosen(() => list.Where(odd).Last());
        Line.Chosen(() => list.Select(fails).Any());
        Line.Chosen(() => array.Select(fails).Any());
        Line.Literal(() => list.Where(odd).Skip(4).First());

        // The default of the package is the speed-optimised System.Linq, which runs a selector once for one element.
        Line.Chosen(() => list.Select(triple).ElementAt(3));
        var compact = AppContext.TryGetSwitch("System.Linq.Enumerable.IsSizeOptimized", out var on) && on;
        if (!compact && Line.Calls != 1)
        {
            throw new InvalidOperationException(
                "the selector under the ElementAt of the row above ran " + Line.Calls + " times, not once");
        }
    }
}
