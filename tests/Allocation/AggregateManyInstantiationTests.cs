using System.Globalization;
using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class AggregateManyInstantiationTests
{
    private const int Types = 2400;

    private const string Driver = """
        using System;
        using System.Linq;
        using System.Reflection;

        var method = typeof(Sites).GetMethod("Run")!;
        var calls = new Func<int>[@TYPES@];
        for (var i = 0; i < calls.Length; i++)
            calls[i] = (Func<int>)Delegate.CreateDelegate(
                typeof(Func<int>), method.MakeGenericMethod(Sites.Kinds[i]));
        long sum = 0, largest = 0;
        for (var i = 0; i < calls.Length; i++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            if (calls[i]() != 3) throw new InvalidOperationException("wrong");
            var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            sum += bytes;
            if (bytes > largest) largest = bytes;
        }
        Console.WriteLine("sum|" + sum);
        Console.WriteLine("largest|" + largest);

        """;

    [Theory]
    [InlineData(
        "var a = new int[3];\n        T? kept = a.Where(x => x >= 0).Aggregate(default(T), (t, x) => t);\n"
            + "        return kept is null ? a.Length : 0;",
        "var a = new int[3];\n        T? kept = Enumerable.Aggregate(\n"
            + "            Enumerable.Where(a, x => x >= 0), default(T), (t, x) => t);\n"
            + "        return kept is null ? a.Length : 0;")]
    [InlineData(
        "var a = new T[3];\n        return a.Select(x => x).Aggregate(0, (n, x) => n + 1);",
        "var a = new T[3];\n        return Enumerable.Aggregate(Enumerable.Select(a, x => x), 0, (n, x) => n + 1);")]
    [InlineData(
        "var a = new T[3];\n        return a.Select(x => x).Aggregate(0, (n, x) => n + 1, n => n);",
        "var a = new T[3];\n        return Enumerable.Aggregate(\n"
            + "            Enumerable.Select(a, x => x), 0, (n, x) => n + 1, n => n);")]
    [InlineData(
        "var a = new T[3];\n        return a.Select(x => x).Aggregate((p, q) => p) is null ? a.Length : 0;",
        "var a = new T[3];\n        return Enumerable.Aggregate(Enumerable.Select(a, x => x), (p, q) => p) is null\n"
            + "            ? a.Length\n            : 0;")]
    [InlineData(
        "var a = new T[3];\n        return a.Select(x => x).Aggregate(default(T), (t, x) => t) is null"
            + " ? a.Length : 0;",
        "var a = new T[3];\n        return Enumerable.Aggregate(\n"
            + "            Enumerable.Select(a, x => x), default(T), (t, x) => t) is null ? a.Length : 0;")]
    [InlineData(
        "var a = new T[3];\n        return a.Select(x => x).Aggregate(default(T), (t, x) => x, t => a.Length);",
        "var a = new T[3];\n        return Enumerable.Aggregate(\n"
            + "            Enumerable.Select(a, x => x), default(T), (t, x) => x, t => a.Length);")]
    public void TheFirstCallsOfManyInstantiationsOfOneGenericSiteAllocateNoMoreInSumThanSystemLinq(
        string fused,
        string classic)
    {
        string[] properties =
        [
            "-p:Configuration=Release", "-p:TieredCompilation=false", "-p:TieredPGO=false",
        ];
        var (generated, generatedRun) = FreshRuns.Least(Program(fused), properties);
        var (linq, _) = FreshRuns.Least(Program(classic), properties);

        Assert.NotEmpty(generatedRun.GeneratedFiles);
        var report = string.Join(
            Environment.NewLine,
            "sum generated " + generated["sum"] + " system.linq " + linq["sum"],
            "largest single first call generated " + generated["largest"] + " system.linq " + linq["largest"]);
        TestContext.Current.TestOutputHelper?.WriteLine(report);
        Assert.True(generated["sum"] <= linq["sum"], report);
        Assert.True(generated["largest"] <= linq["largest"], report);
    }

    private static string Program(string body)
    {
        var text = new StringBuilder(
            Driver.Replace("@TYPES@", Types.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal));
        text.Append("\nstatic class Sites\n{\n    public static readonly Type[] Kinds =\n    [\n");
        for (var i = 0; i < Types; i++)
        {
            text.Append("        typeof(K" + i + "),\n");
        }

        text.Append("    ];\n\n    public static int Run<T>()\n    {\n        " + body + "\n    }\n}\n");
        for (var i = 0; i < Types; i++)
        {
            text.Append("sealed class K" + i + " { }\n");
        }

        return text.ToString();
    }
}
