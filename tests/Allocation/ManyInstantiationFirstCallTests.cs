using System.Globalization;
using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

// A fresh process makes the first call of one generic site at many element types, one side per process: the runtime
// hands out the static storage of every new type in chunks and charges a chunk to the call that exhausts the current
// one. The sums of the first calls of both sides are compared and the largest single call of each side is printed.
public sealed class ManyInstantiationFirstCallTests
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
        long sum = 0, largest = 0, lumps = 0;
        for (var i = 0; i < calls.Length; i++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            if (calls[i]() != 3) throw new InvalidOperationException("wrong");
            var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            sum += bytes;
            if (bytes > largest) largest = bytes;
            if (bytes >= 4096) lumps++;
        }
        Console.WriteLine("sum|" + sum);
        Console.WriteLine("largest|" + largest);
        Console.WriteLine("lumps|" + lumps);

        """;

    private static readonly string[] Properties =
        ["-p:TieredCompilation=false", "-p:TieredPGO=false", "-p:ConcurrentGarbageCollection=false"];

    [Theory]
    [InlineData("Release", "a.Select(x => x).ToArray().Length",
        "Enumerable.ToArray(Enumerable.Select(a, x => x)).Length")]
    [InlineData("Debug", "a.Select(x => x).ToArray().Length",
        "Enumerable.ToArray(Enumerable.Select(a, x => x)).Length")]
    [InlineData("Release", "Enumerable.Repeat(a[0], 3).Select(x => x).ToArray().Length",
        "Enumerable.ToArray(Enumerable.Select(Enumerable.Repeat(a[0], 3), x => x)).Length")]
    [InlineData("Release", "Enumerable.Range(0, 3).Select(i => a[i]).ToArray().Length",
        "Enumerable.ToArray(Enumerable.Select(Enumerable.Range(0, 3), i => a[i])).Length")]
    [InlineData("Release", "Enumerable.Repeat(a[0], 3).Count()", "Enumerable.Count(Enumerable.Repeat(a[0], 3))")]
    [InlineData("Release", "Enumerable.Repeat(a[0], 3).Where(x => x is null).Count()",
        "Enumerable.Count(Enumerable.Where(Enumerable.Repeat(a[0], 3), x => x is null))")]
    [InlineData("Release", "Enumerable.Repeat(a[0], 3).Select(x => x).ToList().Count",
        "Enumerable.ToList(Enumerable.Select(Enumerable.Repeat(a[0], 3), x => x)).Count")]
    [InlineData("Release", "Enumerable.Range(0, 3).Select(i => a[i]).Count()",
        "Enumerable.Count(Enumerable.Select(Enumerable.Range(0, 3), i => a[i]))")]
    [InlineData("Release", "Enumerable.Range(0, 3).Select(i => a[i]).ToList().Count",
        "Enumerable.ToList(Enumerable.Select(Enumerable.Range(0, 3), i => a[i])).Count")]
    public void TheFirstCallsOfManyInstantiationsOfOneGenericSiteAllocateNoMoreInSumThanSystemLinq(
        string configuration,
        string chain,
        string reference)
    {
        string[] properties = ["-p:Configuration=" + configuration, .. Properties];
        var (generated, generatedRun) = FreshRuns.Least(Program(chain), properties);
        var (linq, linqRun) = FreshRuns.Least(Program(reference), properties);

        Assert.NotEmpty(generatedRun.GeneratedFiles);
        Assert.Empty(linqRun.GeneratedFiles);
        var report = string.Join(
            Environment.NewLine,
            chain + " instantiations " + Types,
            "sum generated " + generated["sum"] + " system.linq " + linq["sum"],
            "largest single first call generated " + generated["largest"] + " system.linq " + linq["largest"],
            "calls of 4096 bytes or more generated " + generated["lumps"] + " system.linq " + linq["lumps"]);
        TestContext.Current.TestOutputHelper?.WriteLine(report);
        Assert.True(generated["sum"] < linq["sum"], report);
    }

    private static string Program(string chain) =>
        Driver.Replace("@TYPES@", Types.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
        + Sites(chain)
        + Classes();

    private static string Sites(string chain)
    {
        var text = new StringBuilder();
        text.AppendLine("\nstatic class Sites\n{");
        text.AppendLine("    public static readonly Type[] Kinds =\n    [");
        for (var i = 0; i < Types; i++)
        {
            text.AppendLine("        typeof(K" + i + "),");
        }

        text.AppendLine("    ];\n");
        text.AppendLine("    public static int Run<T>()\n    {\n        var a = new T[3];");
        text.AppendLine("        return " + chain + ";\n    }");
        text.AppendLine("}\n");
        return text.ToString();
    }

    private static string Classes() =>
        string.Concat(Enumerable.Range(0, Types).Select(i => "sealed class K" + i + " { }\n"));
}
