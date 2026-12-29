namespace LinqLite.Integration.Tests;

// Consumer programs that call chains over the generated roots; every line prints a value or the failure of its chain.
internal static class RootPrograms
{
    private const string Head = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using static System.Linq.Enumerable;

        """;

    private const string Tail = """

        static class T
        {
            public static void Run<R>(string label, Func<R> go)
            {
                try { Console.WriteLine(label + " = " + go()); }
                catch (Exception e)
                {
                    Console.WriteLine(label + " ! " + e.GetType().FullName + " " + (e as ArgumentException)?.ParamName);
                }
            }

            public static bool P(int x) { Console.WriteLine("p" + x); return x % 2 == 1; }

            public static int F(int x) { Console.WriteLine("f" + x); return x * 3; }

            public static V Seen<V>(string label, V value) { Console.WriteLine("seen " + label); return value; }

            public static V Failed<V>(V value, bool fails) => fails ? throw new InvalidCastException() : value;

            public static string List<V>(List<V> list) => string.Join(",", list) + " of " + list.Capacity;

            public static string Array<V>(V[] array) => string.Join(",", array) + " in " + array.GetType().Name;
        }

        static class Mine
        {
            public static IEnumerable<int> Range(int start, int count) => new[] { start, count };

            public static IEnumerable<int> Repeat(int element, int count) => new[] { element, count };
        }
        """;

    public static string Of(string statements) => Head + statements + "\n" + Tail;

    public static string Printing(string expression) => Of("Console.WriteLine(" + expression + ");");

    public static string Running(params string[] expressions) => Of(string.Join(
        '\n',
        expressions.Select((expression, at) => "T.Run(\"" + at + "\", () => " + expression + ");")));
}
