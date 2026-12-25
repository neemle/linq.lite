namespace LinqLite.PackConsumer.Tests;

// Queries the step is kept from patching, over several sources and with method links before and after the clauses.
internal static class LeftProgram
{
    private const string Main = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] a = { 1, 2, 3, 4, 5 };
        var list = new List<int> { 5, 4, 3 };
        int[] none = Array.Empty<int>();

        foreach (var source in new[] { a, none, null! })
        {
            Print(source);
        }

        Try(() => (from x in list where P(x) select x).Count());
        Try(() => (from x in list where P(x) select F(x)).ToList().Count);
        Try(() => (from x in list select F(x)).First());

        void Print(int[] items)
        {
            Try(() => (from x in items where P(x) select x).Count());
            Try(() => (from x in items where P(x) select F(x)).Sum());
            Try(() => (from x in items where P(x) select x).First());
            Try(() => (from x in items select F(x)).ToArray().Length);
            Try(() => (from x in items where P(x) select x).Any() ? 1 : 0);
            Try(() => (from x in items.Where(y => P(y)) where x > 1 select x).Count());
            Try(() => (from x in items.Skip(1) select F(x)).Sum());
            Try(() => (from x in items where P(x) select x).Select(y => F(y)).Sum());
            Try(() => (from x in items.Select(y => F(y)) where P(x) select x).Take(2).Count());
        }

        static bool P(int x)
        {
            Console.WriteLine("p" + x);
            return x % 2 == 1;
        }

        static int F(int x)
        {
            Console.WriteLine("f" + x);
            return x * 3;
        }

        static void Try(Func<int> call)
        {
            try
            {
                Console.WriteLine(call());
            }
            catch (ArgumentNullException thrown)
            {
                Console.WriteLine(thrown.GetType().Name + " " + thrown.ParamName);
            }
            catch (InvalidOperationException thrown)
            {
                Console.WriteLine(thrown.GetType().Name);
            }
        }
        """;

    public static void Write(Consumer consumer) => consumer.WriteApp(Main);
}
