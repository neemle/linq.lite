using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class GenericThrowTests
{
    private const string Calls = """
        static class Calls
        {
            public static int N;

            public static int Tick(int value)
            {
                N++;
                return value;
            }

            public static int Throw(int value, int at) => value == at ? throw new InvalidOperationException() : value;
        }
        """;

    private static readonly GenericThrowCase[] All =
    [
        new(
            "overflow-sum",
            "int",
            "a.Select(f).Select(g).Sum()",
            "x => Calls.Tick(int.MaxValue / 2)",
            "x => Calls.Tick(x + 1)"),
        new(
            "first-selector-throws",
            "int",
            "a.Select(f).Select(g).Count()",
            "x => Calls.Tick(Calls.Throw(x, 3))",
            "x => Calls.Tick(x)"),
        new(
            "second-selector-throws",
            "int",
            "a.Select(f).Select(g).Sum()",
            "x => Calls.Tick(x)",
            "x => Calls.Tick(Calls.Throw(x, 4))"),
        new(
            "buffered-to-list-throws",
            "List<int>",
            "a.Where(p).Select(f).Select(g).ToList()",
            "x => Calls.Tick(x)",
            "x => Calls.Tick(Calls.Throw(x, 4))"),
        new(
            "sized-to-list-throws",
            "List<int>",
            "a.Select(f).Select(g).ToList()",
            "x => Calls.Tick(x)",
            "x => Calls.Tick(Calls.Throw(x, 2))"),
    ];

    public static TheoryData<string, bool> Cases
    {
        get
        {
            var data = new TheoryData<string, bool>();
            foreach (var item in All)
            {
                data.Add(item.Name, false);
                data.Add(item.Name, true);
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void ALambdaThatThrowsStopsTheChainAtTheElementAndTheNextCallOfTheSiteWorks(string name, bool overList)
    {
        var item = All.Single(candidate => candidate.Name == name);
        var source = Program(item, overList);

        var classic = Harness.Classic(source);
        var generated = Parity.Intercepted(source);

        Assert.Null(classic.Failure);
        Assert.Equal(classic.Output, generated.Output);
        Assert.Contains("calls", generated.Output, StringComparison.Ordinal);
    }

    private static string Program(GenericThrowCase item, bool overList) =>
        "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n"
        + (overList ? "List<int> a = new() { 1, 2, 3, 4, 5 };\n" : "int[] a = { 1, 2, 3, 4, 5 };\n")
        + "Func<int, int> f = " + item.First + ";\nFunc<int, int> g = " + item.Second + ";\n"
        + "Func<int, bool> p = x => x > 1;\n"
        + "for (var round = 0; round < 2; round++)\n{\n"
        + "    try\n    {\n"
        + "        var r = G.Run(a, f, g, p);\n"
        + "        Console.WriteLine(" + (item.Result == "int" ? "r" : "string.Join(\",\", r)") + ");\n"
        + "    }\n"
        + "    catch (Exception e)\n    {\n        Console.WriteLine(e.GetType().Name);\n    }\n"
        + "    Console.WriteLine(\"calls \" + Calls.N);\n}\n\n"
        + "static class G\n{\n    public static " + item.Result + " Run<T>(" + (overList ? "List<T>" : "T[]")
        + " a, Func<T, int> f, Func<int, int> g, Func<T, bool> p)\n        => " + item.Chain + ";\n}\n\n" + Calls;
}
