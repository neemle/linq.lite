namespace LinqLite.Integration.Tests;

internal static class DocumentCorpus
{
    public const string Source = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] a = { 1, 2, 3, 4, 5 };
        var list = new List<int> { 1, 2, 3, 4, 5 };
        var texts = new[] { "a", "bb", "ccc" };
        Console.WriteLine(Closed.Run(a, list, texts));
        Console.WriteLine(Open.Where(a, x => x > 1) + Open.Other(texts, s => s.Length > 1));
        Console.WriteLine(Open.Layered(a, x => x * 2, y => y > 2));
        Console.WriteLine(Open.Layered(texts, s => s.Length, y => y > 1));

        static class Closed
        {
            public static int Run(int[] a, List<int> list, string[] texts)
            {
                var n = 0;
                n += a.Where(x => x > 1).Count();
                n += a.Where(x => x > 2).Count();
                n += a.Where(x => x > 1).Select(x => x * 2).Sum();
                n += a.Where(x => x > 2).Select(x => x * 3).Sum();
                n += list.Where(x => x > 1).Count();
                n += texts.Where(x => x.Length > 1).Count();
                n += a.Select(x => x + 1).Where(x => x > 2).ToList().Count;
                n += a.Where(x => x > 1).ToArray().Length;
                n += a.Where(x => x > 3).Any() ? 1 : 0;
                n += a.Select(x => x * 2).Where(x => x > 3).First();
                n += list.Select(x => x * 2).Where(x => x > 3).Last();
                return n;
            }
        }

        static class Open
        {
            public static int Where<TItem>(TItem[] items, Func<TItem, bool> keep) => items.Where(keep).Count();

            public static int Other<TOther>(TOther[] items, Func<TOther, bool> keep) => items.Where(keep).Count();

            public static int Layered<T, U>(T[] items, Func<T, U> map, Func<U, bool> keep) =>
                items.Select(map).Where(keep).Count();
        }
        """;

    public static string With(params string[] declarations) => Source + "\n" + string.Join("\n", declarations);
}
