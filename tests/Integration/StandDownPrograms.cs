namespace LinqLite.Integration.Tests;

// One library class whose rows print what a System.Linq of either build does: the reproductions of LINQ-360 and
// LINQ-361, the wider chains of the latter and chains whose lambda count differs between the two builds.
internal static class StandDownPrograms
{
    public const string Switched = "size-optimised True";

    public const string Unswitched = "size-optimised False";

    public const string Library = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;

        public static class Shared
        {
            private static int calls;

            public static void Run()
            {
                Console.WriteLine("size-optimised " + (AppContext.TryGetSwitch(
                    "System.Linq.Enumerable.IsSizeOptimized", out var on) && on));
                Subclass(new Odd());
                Changed();
                Counted([1, 2, 3, 4, 5], [1, 2, 3, 4, 5]);
                Generic([1, 2, 3, 4, 5], x => x + 1);
                Generic(["a", "bb", "ccc", "dd", "e"], x => x + "!");
                Refused([1, 2, 3]);
            }

            private static void Subclass(List<int> odd)
            {
                Row("subclass count", () => odd.Where(x => Seen(x) > 0).Count());
                Row("subclass first", () => odd.Where(x => Seen(x) > 0).First());
                Row("subclass list", () => odd.Where(x => Seen(x) > 0).ToList());
                Row("subclass sum", () => odd.Where(x => Seen(x) > 0).Sum());
                Row("subclass select count", () => odd.Select(x => Seen(x) + 1).Count());
                Row("subclass select sum", () => odd.Select(x => Seen(x) + 1).Sum());
            }

            private static void Changed()
            {
                Row("removed to list", () =>
                {
                    List<int> a = [1, 2, 3, 4, 5];
                    return a.Select(x => { if (++calls == 2) a.RemoveAt(0); return x; }).ToList();
                });
                Row("removed to array", () =>
                {
                    List<int> a = [1, 2, 3, 4, 5];
                    return a.Select(x => { if (++calls == 2) a.RemoveAt(0); return x; }).ToArray();
                });
                Row("grown where where array",
                    () => { List<int> a = [1, 2, 3]; return a.Where(x => x > 0).Where(x => Grow(a, x)).ToArray(); });
                Row("grown where select list",
                    () => { List<int> a = [1, 2, 3]; return a.Where(x => Grow(a, x)).Select(x => x).ToList(); });
                Row("grown where where last",
                    () => { List<int> a = [1, 2, 3]; return a.Where(x => x > 0).Where(x => Grow(a, x)).Last(); });
                Row("grown select count",
                    () => { List<int> a = [1, 2, 3]; return a.Select(x => Grown(a, x)).Count(); });
                Row("grown select contains",
                    () => { List<int> a = [1, 2, 3]; return a.Select(x => Grown(a, x)).Contains(7); });
                Row("grown select last",
                    () => { List<int> a = [1, 2, 3]; return a.Select(x => Grown(a, 4 - x)).LastOrDefault(); });
                Row("grown take select list", () =>
                {
                    List<int> l = [2];
                    return l.Take(2).Select(x => { if (l.Count == 1) l.Add(9); return x; }).ToList();
                });
                Row("grown where any",
                    () => { List<int> a = [1, 2, 3]; return a.Where(x => Grow(a, x) && x > 2).Any(); });
                Row("grown where select first", () =>
                {
                    List<int> a = [1, 2, 3];
                    return a.Where(x => Grow(a, x) && x > 2).Select(x => x).First();
                });
                Row("written array last",
                    () => { int[] r = [1, 2]; return r.Where(x => { r[1] = 9; return x < 9; }).Last(); });
            }

            private static void Counted(List<int> list, int[] array)
            {
                Row("select skip select skip",
                    () => list.Select(x => Seen(x)).Skip(-1).Select(x => Seen(x)).Skip(3).ToArray());
                Row("select last", () => list.Select(x => Seen(x)).Last());
                Row("select element at", () => list.Select(x => Seen(x)).ElementAt(3));
                Row("where last", () => list.Where(x => Seen(x) > 0).Last());
                Row("select any", () => array.Select(x => Seen(x)).Any());
                Row("throwing select any", () => array.Select(x => Seen(x) / (x - 1)).Any());
                Row("select max", () => array.Select(x => Seen(x)).Max());
                Row("append count", () => list.Append(6).Count());
                Row("prepend sum", () => array.Prepend(0).Sum());
            }

            private static void Generic<T>(T[] items, Func<T, T> map)
            {
                List<T> list = [.. items];
                Row("open where count", () => items.Where(x => Seen(x) is not null).Count());
                Row("open select last", () => list.Select(x => map(Seen(x))).Last());
                Row("open select skip", () => list.Select(x => map(Seen(x))).Skip(-1).Select(map).Skip(3).ToArray());
                Row("open select element at", () => items.Select(x => map(Seen(x))).ElementAt(2));
                Row("open where aggregate", () => list.Where(x => Seen(x) is not null).Aggregate((_, x) => x));
                Row("open select fold", () => list.Select(x => map(Seen(x)))
                    .Aggregate(0L, (n, _) => n + 1, n => n.ToString()));
            }

            private static void Refused(List<int> list)
            {
                Row("null source", () => ((List<int>)null!).Where(x => x > 0).Count());
                Row("null predicate", () => list.Where((Func<int, bool>)null!).Count());
                Row("null selector", () => list.Where(x => x > 0).Select((Func<int, int>)null!).Sum());
                Row("index past end", () => list.Select(x => Seen(x)).ElementAt(9));
                Row("nothing passes", () => list.Where(x => Seen(x) > 9).First());
            }

            private static T Seen<T>(T value)
            {
                calls++;
                return value;
            }

            private static bool Grow(List<int> items, int x)
            {
                Grown(items, x);
                return true;
            }

            private static int Grown(List<int> items, int x)
            {
                calls++;
                if (x == 2)
                {
                    items.Add(9);
                }

                return x;
            }

            private static void Row(string name, Func<object?> chain)
            {
                calls = 0;
                string result;
                try
                {
                    result = Text(chain());
                }
                catch (Exception thrown)
                {
                    result = thrown.GetType().Name + " " + (thrown as ArgumentException)?.ParamName;
                }

                Console.WriteLine(name + ": " + result + ", calls " + calls);
            }

            private static string Text(object? value) => value is IEnumerable items and not string
                ? string.Join(",", items.Cast<object>())
                : value?.ToString() ?? "null";

            private sealed class Odd : List<int>, IEnumerable<int>
            {
                public Odd()
                    : base([1, 2, 3])
                {
                }

                IEnumerator<int> IEnumerable<int>.GetEnumerator()
                {
                    yield return 100;
                    yield return 200;
                }
            }
        }
        """;

    public const string Caller = "Shared.Run();";

    public static readonly IReadOnlyDictionary<string, string> Application = new Dictionary<string, string>
    {
        ["Program.cs"] = Caller,
        ["Shared.cs"] = Library,
    };
}
