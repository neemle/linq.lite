using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ToArrayGenericTests
{
    private static readonly string[] Domains = ["int", "string", "Box", "int?", "Tracked"];

    private static readonly string[] Items =
    [
        "1, 2, 3, 4, 5",
        "\"s1\", \"s2\", \"s3\", \"s4\", \"s5\"",
        "new Box(1), new Box(2), new Box(3), new Box(4), new Box(5)",
        "1, null, 3, null, 5",
        "new Tracked(1), new Tracked(2), new Tracked(3), new Tracked(4), new Tracked(5)",
    ];

    public static TheoryData<int, bool, int> Cases
    {
        get
        {
            var data = new TheoryData<int, bool, int>();
            for (var domain = 0; domain < Domains.Length; domain++)
            {
                foreach (var overList in new[] { false, true })
                {
                    foreach (var length in new[] { 0, 1, 5 })
                    {
                        data.Add(domain, overList, length);
                    }
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void ToArrayAtAGenericSiteGivesWhatSystemLinqGivesForTheTypeItIsClosedOver(
        int domain,
        bool overList,
        int length)
    {
        var result = Parity.Intercepted(Program(Domains[domain], Items[domain], overList, length));

        Assert.Null(result.Failure);
        Assert.Contains("independent True", result.Output, StringComparison.Ordinal);
        Assert.DoesNotContain("alias True", result.Output, StringComparison.Ordinal);
    }

    private static string Program(string domain, string items, bool overList, int length)
    {
        var values = string.Join(", ", items.Split(", ").Take(length));
        var root = overList ? "new List<" + domain + "> { " + values + " }" : "new " + domain + "[] { " + values + " }";
        return "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n"
            + "G.Run<" + domain + ">(" + root + ", x => true, x => x);\n\n"
            + Methods(overList) + "\n" + Types;
    }

    private static string Methods(bool overList)
    {
        var root = overList ? "List<E>" : "E[]";
        return "static class G\n{\n"
            + "    public static void Run<E>(" + root + " a, Func<E, bool> p, Func<E, E> g)\n    {\n"
            + "        Show(\"select\", Select(a, g), a);\n"
            + "        Show(\"where\", Where(a, p), a);\n"
            + "        Show(\"both\", Both(a, p, g), a);\n"
            + "        Show(\"twice\", Twice(a, g), a);\n"
            + "        Show(\"wheretwice\", WhereTwice(a, p, g), a);\n"
            + "        Show(\"mapped\", Mapped(a, x => (x, x)), a);\n"
            + "    }\n\n"
            + "    static void Show<R>(string name, R[] result, object a)\n    {\n"
            + "        Console.WriteLine(name + \" \" + result.GetType() + \" \" + result.Length + \" \"\n"
            + "            + string.Join(\",\", result.Select(item => item?.ToString() ?? \"null\")));\n"
            + "        Console.WriteLine(\"alias \" + ReferenceEquals(result, a) + \" independent \" + "
            + "!ReferenceEquals(result, a));\n"
            + "    }\n\n"
            + "    static E[] Select<E>(" + root + " a, Func<E, E> g) => a.Select(g).ToArray();\n"
            + "    static E[] Where<E>(" + root + " a, Func<E, bool> p) => a.Where(p).ToArray();\n"
            + "    static E[] Both<E>(" + root + " a, Func<E, bool> p, Func<E, E> g) "
            + "=> a.Where(p).Select(g).ToArray();\n"
            + "    static E[] Twice<E>(" + root + " a, Func<E, E> g) => a.Select(g).Select(g).ToArray();\n"
            + "    static E[] WhereTwice<E>(" + root + " a, Func<E, bool> p, Func<E, E> g)\n"
            + "        => a.Where(p).Select(g).Select(g).ToArray();\n"
            + "    static (E, E)[] Mapped<E>(" + root + " a, Func<E, (E, E)> f) => a.Select(f).ToArray();\n"
            + "}\n";
    }

    private const string Types = """
        sealed class Box
        {
            public Box(int number) => Number = number;

            public int Number { get; }

            public override string ToString() => "Box" + Number;
        }

        sealed class Tracked
        {
            public Tracked(int number) => Number = number;

            public int Number { get; }

            public override string ToString() => "Tracked" + Number;
        }
        """;
}
