namespace LinqLite.Integration.Tests;

internal static class SharedShapeAllocationPrograms
{
    private const string Usings = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n"
        + "using System.Reflection;\n\n";

    private const string Kept = """

        static class Slots
        {
            public static string Kept()
            {
                const BindingFlags statics = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                const BindingFlags fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                var occupied = 0;
                var kept = 0;
                var types = typeof(Slots).Assembly.GetTypes();
                var tags = new List<Type>();
                foreach (var type in types)
                    if (type.IsValueType && Plain(type).StartsWith("Tag")) tags.Add(type);
                var closed = new List<Type>();
                foreach (var open in types) Close(open, tags, closed);
                foreach (var type in closed)
                {
                    foreach (var slot in type.GetFields(statics))
                    {
                        if (!slot.Name.StartsWith("s_free")) continue;
                        var free = slot.GetValue(null);
                        if (free is null) continue;
                        occupied++;
                        foreach (var field in slot.FieldType.GetFields(fields))
                            if (!field.FieldType.IsValueType && field.Name != "_spare"
                                && field.GetValue(free) is not null) kept++;
                    }
                }

                return occupied + " " + kept;
            }

            static string Plain(Type type) => type.Name[(type.Name.IndexOf("__") + 2)..];

            static void Close(Type open, List<Type> tags, List<Type> closed)
            {
                var arity = open.GetGenericArguments().Length;
                var own = arity - (open.DeclaringType?.GetGenericArguments().Length ?? 0);
                var arguments = new Type[arity];
                Array.Fill(arguments, typeof(int));
                if (own == 0 || !open.Name.StartsWith("Wide"))
                {
                    closed.Add(arity == 0 ? open : open.MakeGenericType(arguments));
                    return;
                }

                foreach (var tag in tags)
                {
                    if (tag.Namespace != open.Namespace) continue;
                    arguments[arity - 1] = tag;
                    closed.Add(open.MakeGenericType(arguments));
                }
            }
        }
        """;

    private const string Steady = """
        for (var n = 0; n < 500; n++) Run.Sink += Run.Round();
        long worst = 0, total = 0;
        for (var n = 0; n < 2000; n++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            Run.Sink += Run.Round();
            var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            total += bytes;
            if (bytes > worst) worst = bytes;
        }

        Console.WriteLine(worst + " " + total + " " + Run.Sink + " " + Slots.Kept());

        static class Run
        {
            public static long Sink;
            static readonly ROOT Items = new[] { 1, 2, 3, 4, 5, 6 }.ToFRESH();
            static readonly Func<int, bool> Big = x => x > 2;
            static readonly Func<int, bool> Odd = x => x % 2 == 1;
            static readonly Func<int, int> Twice = x => x * 2;
        MEMBERS
        }
        """;

    private const string Faulted = """
        long other = 0, first = 0, second = 0;
        for (var n = 0; n < 1500; n++)
        {
            Run.Mode = n % 2 == 0 ? "FAULT" : "none";
            try { Run.Sink += Run.Faulty(); }
            catch (Exception) { }
            Run.Mode = "none";
            var start = GC.GetAllocatedBytesForCurrentThread();
            Run.Sink += Run.Other();
            var mid = GC.GetAllocatedBytesForCurrentThread();
            Run.Sink += Run.Faulty();
            var next = GC.GetAllocatedBytesForCurrentThread();
            Run.Sink += Run.Faulty();
            var end = GC.GetAllocatedBytesForCurrentThread();
            if (n < 500) continue;
            other = Math.Max(other, mid - start);
            first = Math.Max(first, next - mid);
            second = Math.Max(second, end - next);
        }

        Console.WriteLine(other + " " + first + " " + second + " " + Slots.Kept());

        static class Run
        {
            public static long Sink;
            public static string Mode = "none";
            static readonly ROOT Items = new[] { 1, 2, 3, 4, 5, 6 }.ToFRESH();
            static readonly Func<int, bool> Big = x => x > 2;
            static readonly Func<int, bool> Failing = x => throw new InvalidOperationException();

            static Func<int, bool> Later() => Mode switch
            {
                "null link" => null!,
                "throwing link argument" => throw new InvalidOperationException(),
                "throwing lambda" => Failing,
                _ => Big,
            };

            static Func<int, bool> Last() => Mode switch
            {
                "null terminal" => null!,
                "throwing terminal argument" => throw new InvalidOperationException(),
                _ => Big,
            };

        MEMBERS
        }
        """;

    private const string ClosedFaulty = """
            public static int Faulty() => Items.Where(Big).Where(Later()).Count(Last());
            public static int Other() => Items.Where(Big).Where(Big).Count(Big);
        """;

    private const string GenericFaulty = """
            public static int Faulty() => Site(Items);
            public static int Other() => Pair(Items, Big);
            static int Site<T>(ROOT_OF_T a) => a.Where((Func<T, bool>)(object)Big)
                .Where((Func<T, bool>)(object)Later()!).Count((Func<T, bool>)(object)Last()!);
            static int Pair<T>(ROOT_OF_T a, Func<T, bool> p) => a.Where(p).Where(p).Count(p);
        """;

    public static readonly Dictionary<string, (int Sources, string Members)> Rows = new()
    {
        ["closed alternately"] = (1, """
                public static long Round() => First() + Second();
                static int First() => Items.Where(x => x > 1).Select(x => x * 2).Sum();
                static int Second() => Items.Where(x => x > 2).Select(x => x * 3).Sum();
            """),
        ["closed later link argument"] = (1, """
                public static long Round() => Outer();
                static int Outer() => Items.Where(x => x > 1).Select(Pick()).Sum();
                static Func<int, int> Pick() { Sink += Inner(); return Twice; }
                static int Inner() => Items.Where(x => x > 2).Select(x => x * 3).Sum();
            """),
        ["closed terminal predicate argument"] = (1, """
                public static long Round() => Outer();
                static int Outer() => Items.Where(x => x > 1).Select(x => x * 2).Count(Limit());
                static Func<int, bool> Limit() { Sink += Inner(); return Big; }
                static int Inner() => Items.Where(x => x > 2).Select(x => x * 3).Count(Big);
            """),
        ["closed from inside a lambda"] = (1, """
                static readonly Func<int, int> Nest = x => x + Inner();
                public static long Round() => Outer();
                static int Outer() => Items.Where(x => x > 1).Select(Nest).Sum();
                static int Inner() => Items.Where(x => x > 2).Select(x => x * 3).Sum();
            """),
        ["generic alternately"] = (1, """
                public static long Round() => First(Items, Big) + Second(Items, Odd);
                static int First<T>(ROOT_OF_T a, Func<T, bool> p) => a.Where(p).Count();
                static int Second<U>(ROOT_OF_U a, Func<U, bool> p) => a.Where(p).Count();
            """),
        ["generic later link argument"] = (1, """
                public static long Round() => Outer(Items, Big);
                static int Outer<T>(ROOT_OF_T a, Func<T, bool> p) => a.Where(p).Where(Pick(a, p)).Count();
                static Func<T, bool> Pick<T>(ROOT_OF_T a, Func<T, bool> p) { Sink += Inner(a, p); return p; }
                static int Inner<T>(ROOT_OF_T a, Func<T, bool> p) => a.Where(p).Where(p).Count();
            """),
        ["generic terminal predicate argument"] = (1, """
                public static long Round() => Outer(Items, Big);
                static int Outer<T>(ROOT_OF_T a, Func<T, bool> p) => a.Where(p).Count(Limit(a, p));
                static Func<T, bool> Limit<T>(ROOT_OF_T a, Func<T, bool> p) { Sink += Inner(a, p); return p; }
                static int Inner<T>(ROOT_OF_T a, Func<T, bool> p) => a.Where(p).Count(p);
            """),
        ["generic from inside a lambda"] = (1, """
                static readonly Func<int, bool> Nest = x => x > Inner(Items, Odd) - 3;
                public static long Round() => Outer(Items, Nest);
                static int Outer<T>(ROOT_OF_T a, Func<T, bool> p) => a.Where(p).Count();
                static int Inner<T>(ROOT_OF_T a, Func<T, bool> p) => a.Where(p).Count();
            """),
        ["generic where after select from inside a lambda"] = (2, """
                static readonly Func<int, int> Nest = x => x + Inner(Items, Twice, Big);
                public static long Round() => Outer(Items, Nest, Big);
                static int Outer<T>(ROOT_OF_T a, Func<T, int> f, Func<int, bool> p) => a.Select(f).Where(p).Sum();
                static int Inner<T>(ROOT_OF_T a, Func<T, int> f, Func<int, bool> p) => a.Select(f).Where(p).Sum();
            """),
        ["generic second select from inside a lambda"] = (2, """
                static readonly Func<int, int> Nest = x => x + Inner(Items, Twice, Twice);
                public static long Round() => Outer(Items, Nest, Twice);
                static int Outer<T>(ROOT_OF_T a, Func<T, int> f, Func<int, int> g) => a.Select(f).Select(g).Sum();
                static int Inner<T>(ROOT_OF_T a, Func<T, int> f, Func<int, int> g) => a.Select(f).Select(g).Sum();
            """),
    };

    public static string SteadyState(string row, bool overList) =>
        Program(Steady.Replace("MEMBERS", Rows[row].Members, StringComparison.Ordinal), overList);

    public static string AfterAFault(string fault, bool generic, bool overList) =>
        Program(
            Faulted.Replace("MEMBERS", generic ? GenericFaulty : ClosedFaulty, StringComparison.Ordinal)
                .Replace("FAULT", fault, StringComparison.Ordinal),
            overList);

    private static string Program(string body, bool overList) =>
        Usings + body
            .Replace("ROOT_OF_T", overList ? "List<T>" : "T[]", StringComparison.Ordinal)
            .Replace("ROOT_OF_U", overList ? "List<U>" : "U[]", StringComparison.Ordinal)
            .Replace("ROOT", overList ? "List<int>" : "int[]", StringComparison.Ordinal)
            .Replace("FRESH", overList ? "List" : "Array", StringComparison.Ordinal)
        + Kept;
}
