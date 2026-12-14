using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ContinuedTerminalAllocationTests
{
    private const string Chain = "a.Where(p)";

    private static readonly (string Terminal, string Continuation)[] Shapes =
    [
        (".Count()", ".CompareTo(1)"),
        (".Select(g).Sum()", ".CompareTo(1)"),
        (".Any()", ".CompareTo(false)"),
        (".Count(p)", ".CompareTo(1)"),
        (".First()", ".CompareTo(1)"),
        (".LastOrDefault()", ".CompareTo(1)"),
        (".ToList()", ".Count"),
        (".Count()", ".ToString(\"D4\")"),
        (".Last()", ".ToString(\"D4\", null)"),
        (".ToList()", ".ToArray()"),
    ];

    public static TheoryData<string, string, bool> Cases
    {
        get
        {
            var data = new TheoryData<string, string, bool>();
            foreach (var (terminal, continuation) in Shapes)
            {
                data.Add(terminal, continuation, false);
                data.Add(terminal, continuation, true);
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void ContinuedCallAllocatesNoMoreThanSystemLinqAndNothingThatTheSameChainDoesNot(
        string terminal,
        string continuation,
        bool overList)
    {
        Compare(terminal, continuation, overList, false);
        Compare(terminal, continuation, overList, true);
    }

    private static void Compare(string terminal, string continuation, bool overList, bool generic)
    {
        var source = Program(Chain + terminal + continuation, overList, generic);
        var classic = Measure(Harness.Classic(source));
        var continued = Harness.Run(source);
        var on = Measure(continued);
        var bare = Measure(Harness.Run(Program(Chain + terminal, overList, generic)));

        TestContext.Current.TestOutputHelper?.WriteLine(
            terminal + continuation + (overList ? " list" : " array") + (generic ? " generic" : " closed")
            + ": off " + classic.Describe() + ", on " + on.Describe() + ", not continued " + bare.Describe());
        Assert.NotEmpty(continued.GeneratedSources);
        Assert.Empty(continued.Diagnostics);
        Assert.True(on.Worst <= classic.Worst);
        Assert.True(on.Total <= classic.Total);
        if (bare.Total == 0 && continuation.StartsWith(".C", StringComparison.Ordinal))
        {
            Assert.Equal(bare, on);
        }

        if (!overList && !terminal.EndsWith("ToList()", StringComparison.Ordinal))
        {
            Assert.Equal(new Measurement(0, 0), bare);
        }
    }

    private static Measurement Measure(HarnessResult result)
    {
        Assert.Null(result.Failure);
        return Measurement.Of(result);
    }

    private static string Program(string expression, bool overList, bool generic)
    {
        var element = generic ? "T" : "int";
        var type = overList ? "List<" + element + ">" : element + "[]";
        var values = "Enumerable.Range(1000, 20)" + (overList ? ".ToList()" : ".ToArray()");
        var method = generic
            ? "Run<T>(" + type + " a, Func<T, bool> p, Func<T, int> g) where T : IComparable<int>, IFormattable"
            : "Run(" + type + " a, Func<int, bool> p, Func<int, int> g)";
        return "#nullable disable\nusing System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n"
            + "var a = " + values + ";\nFunc<int, bool> p = x => (x & 1) == 0;\nFunc<int, int> g = x => x;\n"
            + "for (var n = 0; n < 501; n++) G.Run(a, p, g);\n"
            + "long worst = 0;\nlong total = 0;\n"
            + "for (var n = 0; n < 2997; n++)\n{\n"
            + "    var before = GC.GetAllocatedBytesForCurrentThread();\n"
            + "    G.Run(a, p, g);\n"
            + "    var bytes = GC.GetAllocatedBytesForCurrentThread() - before;\n"
            + "    total += bytes;\n"
            + "    if (bytes > worst) worst = bytes;\n"
            + "}\n"
            + "Console.WriteLine(worst + \" \" + total);\n\n"
            + "static class G\n{\n    public static void " + method + " => Keep(" + expression + ");\n\n"
            + "    static void Keep<TValue>(TValue value)\n    {\n    }\n}\n";
    }
}
