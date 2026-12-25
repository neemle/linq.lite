namespace LinqLite.PackConsumer.Tests;

// The programs of the query consumers: what each chain answers, and whether its warm call allocates as its twin does.
internal static class QueryProgram
{
    public const string Strict = "<LinqLiteQueryRewriteStrict>true</LinqLiteQueryRewriteStrict>";

    public const string Queries = """
        using System.Linq;

        public static class Queries
        {
            public static int Count(int[] a) => (from x in a where x > 2 select x).Count();

            public static int Sum(int[] a) => (from x in a where x > 1 select x * 3).Sum();

            public static int CountTwin(int[] a) => a.Where(x => x > 2).Count();

            public static int SumTwin(int[] a) => a.Where(x => x > 1).Select(x => x * 3).Sum();
        }
        """;

    private const string Main = """
        using System;

        int[] a = { 1, 2, 3, 4, 5 };
        Console.WriteLine(Queries.Count(a) + " " + Queries.Sum(a) + " " + Queries.CountTwin(a) + " "
            + Queries.SumTwin(a));
        Console.WriteLine(Failure(() => Queries.Count(null!)) + " " + Failure(() => Queries.Sum(null!)));
        for (var warm = 0; warm < 3; warm++)
        {
            Queries.Count(a);
            Queries.Sum(a);
            Queries.CountTwin(a);
            Queries.SumTwin(a);
        }

        var count = Allocated(() => Queries.Count(a));
        var sum = Allocated(() => Queries.Sum(a));
        Console.WriteLine((count <= Allocated(() => Queries.CountTwin(a))) + " "
            + (sum <= Allocated(() => Queries.SumTwin(a))));
        Console.WriteLine("zero " + (count == 0) + " " + (sum == 0));

        static string Failure(Func<int> call)
        {
            try
            {
                return call().ToString();
            }
            catch (ArgumentNullException thrown)
            {
                return thrown.GetType().Name + " " + thrown.ParamName;
            }
        }

        static long Allocated(Func<int> call)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            call();
            return GC.GetAllocatedBytesForCurrentThread() - before;
        }
        """;

    public static void Write(Consumer consumer, string properties)
    {
        consumer.WriteApp(Main, properties);
        consumer.Write("app/Queries.cs", Queries);
    }

    // Everything but the last line, which alone says whether the generated code ran.
    public static string Answers(string output) => string.Join('\n', Lines(output)[..^1]);

    public static string Zero(string output) => Lines(output)[^1];

    // The values and the exceptions, without the lines on cost.
    public static string Values(string output) => string.Join('\n', Lines(output)[..^2]);

    // Whether each query allocates at most what its twin in method syntax does.
    public static string AgainstTwins(string output) => Lines(output)[^2];

    private static string[] Lines(string output) =>
        output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
