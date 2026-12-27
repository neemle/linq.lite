using LinqLite.Emit;

namespace LinqLite.Integration.Tests;

// The arguments a terminal is given, typed by the element it reads; every lambda and comparer logs its calls.
internal static class PlanGiven
{
    public static object Of(PlanWorld world, string name) =>
        world.Element == typeof(string) ? Typed<string>(world, name)
        : world.Element == typeof(int) ? Typed<int>(world, name)
        : Typed<long?>(world, name);

    public static T Sample<T>(int number) => typeof(T) == typeof(string)
        ? (T)(object)("v" + number + ".0")
        : typeof(T) == typeof(int) ? (T)(object)number : (T)(object)(long?)number;

    private static object Typed<T>(PlanWorld world, string name)
    {
        var form = TerminalForms.Argument(world.Sink);
        return name switch
        {
            "predicate" => new Func<T, bool>(item => world.Kept(name, item)),
            "selector" => Selected<T>(world, name, form),
            "func" => Folding<T>(world, name, form),
            "comparer" => Comparing<T>(world, form),
            "keySelector" when TerminalForms.Keys(world.Sink) => Lambda<T, int>(world, name, rank => rank),
            "keySelector" => Text<T>(world, name),
            "elementSelector" => Lambda<T, string>(world, name, rank => "e" + rank),
            _ => Plain<T>(world, name),
        };
    }

    private static object Selected<T>(PlanWorld world, string name, TerminalArgumentForm form) =>
        form == TerminalArgumentForm.Projection
            ? Text<T>(world, name)
            : Lambda<T, long?>(world, name, rank => rank % 3 == 0 ? null : (rank % 5) - 2);

    private static object Plain<T>(PlanWorld world, string name) => name switch
    {
        "seed" => "seed",
        "resultSelector" => new Func<string, int>(total =>
        {
            world.Called(name, total);
            return total.Length;
        }),
        "value" => Sample<T>(2)!,
        "index" => Position(world.Situation),
        _ => Second<T>(world),
    };

    // Before the start, the first two, and one past what the source holds.
    private static int Position(PlanSituation situation) =>
        situation.Second == 3 ? situation.Size : situation.Second - 1;

    private static IEnumerable<T> Second<T>(PlanWorld world)
    {
        var situation = world.Situation;
        var length = situation.Second == 0 ? 0 : Math.Max(0, situation.Size + 1 - situation.Second);
        List<T> items = [.. Enumerable.Range(1 + situation.From, length).Select(Sample<T>)];
        return situation.Shape switch
        {
            1 => items.ToArray(),
            2 => items,
            3 => new PlanSecondList<T>(world, items),
            4 => items.Where(_ => true),
            _ => new PlanSecond<T>(world, items),
        };
    }

    private static Func<T, TResult> Lambda<T, TResult>(PlanWorld world, string name, Func<int, TResult> made) => item =>
    {
        world.Called(name, item);
        return made(PlanWorld.Rank(item));
    };

    // A text that is null for every third element, which is what MinBy and the projections have to pass over.
    private static Func<T, string?> Text<T>(PlanWorld world, string name) =>
        Lambda<T, string?>(world, name, rank => rank % 3 == 0 ? null : "k" + (rank % 4));

    private static object Folding<T>(PlanWorld world, string name, TerminalArgumentForm form)
    {
        if (form != TerminalArgumentForm.Fold)
        {
            return new Func<string, T, string>((total, item) =>
            {
                world.Called(name, item);
                return total + " " + item;
            });
        }

        return new Func<T, T, T>((total, item) =>
        {
            world.Called(name, total + " and " + item);
            return PlanWorld.Rank(total) < PlanWorld.Rank(item) ? item : total;
        });
    }

    private static object Comparing<T>(PlanWorld world, TerminalArgumentForm form) => form switch
    {
        TerminalArgumentForm.KeyOrdered => Reversed<string?>(world),
        TerminalArgumentForm.Comparer => Reversed<T>(world),
        _ => EqualityComparer<T>.Create(
            (first, second) =>
            {
                world.Called("equals", first + " and " + second);
                return PlanWorld.Rank(first) % 2 == PlanWorld.Rank(second) % 2;
            },
            item => PlanWorld.Rank(item) % 2),
    };

    private static Comparer<T> Reversed<T>(PlanWorld world) => Comparer<T>.Create((first, second) =>
    {
        world.Called("compare", first + " and " + second);
        return PlanWorld.Rank(second).CompareTo(PlanWorld.Rank(first));
    });
}
