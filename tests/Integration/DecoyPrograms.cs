namespace LinqLite.Integration.Tests;

internal static class DecoyPrograms
{
    public const string Chains = """
        using System.Linq;

        int[] a = [1, 2, 3, 4, 5, 6];
        var list = new global::System.Collections.Generic.List<int>(a);
        string[] texts = ["a", "bb", "ccc"];
        global::System.Console.WriteLine(a.Where(x => x % 2 == 1).Select(x => x * 3).Sum());
        global::System.Console.WriteLine(list.Where(x => x > 1).Where(x => x < 5).Count());
        global::System.Console.WriteLine(string.Join(",", a.Where(x => x > 1).ToArray()));
        global::System.Console.WriteLine(string.Join(",", list.Select(x => x + 1).ToList()));
        global::System.Console.WriteLine(string.Join(",", a.Select(x => x + 1).ToArray()));
        global::System.Console.WriteLine(a.Where(x => x > 2).First());
        global::System.Console.WriteLine(list.Select(x => x * 2).Last(x => x > 2));
        global::System.Console.WriteLine(texts.Where(x => x.Length > 2).Single());
        global::System.Console.WriteLine(a.Select(x => x + 1).ElementAt(2));
        global::System.Console.WriteLine(a.Where(x => x > 0).Aggregate(1, (x, y) => x * y));
        global::System.Console.WriteLine(texts.Select(x => x.Length).Max());
        global::System.Console.WriteLine(a.Where(x => x > 8).Any());
        global::System.Console.WriteLine(Open.Deep(a, x => x * 2, x => x > 2));
        global::System.Console.WriteLine(Open.Deep(texts, x => x.Length, x => x > 1));
        global::System.Console.WriteLine(string.Join(",", Open.Kept(texts)));
        global::System.Console.WriteLine(texts.Select(x => (x.Length, x)).Where(x => x.Length > 1).Count());
        try { global::System.Console.WriteLine(a.Where(x => x > 9).First()); }
        catch (global::System.Exception e) { global::System.Console.WriteLine(e.GetType().FullName); }
        try { global::System.Console.WriteLine(a.Where((global::System.Func<int, bool>)null!).Count()); }
        catch (global::System.Exception e) { global::System.Console.WriteLine(e.GetType().FullName); }

        static class Open
        {
            public static int Deep<T, U>(T[] items, global::System.Func<T, U> map, global::System.Func<U, bool> keep) =>
                items.Where(x => true).Select(map).Where(keep).Select(x => x).Select(x => x).Count();

            public static global::System.Collections.Generic.List<T> Kept<T>(T[] items) =>
                items.Where(x => true).Select(x => x).ToList();
        }
        """;
}
