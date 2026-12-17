using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

// A fresh process makes the first call of one generic site at many element types, one side per process: the runtime
// hands out the static storage of every new type in chunks and charges a chunk to the call that exhausts the current
// one. The sums of the first calls of both sides are compared and the largest single call of each side is printed.
public sealed class ManyInstantiationFirstCallTests
{
    private const int Types = 2400;

    private const string Generated = "a.Select(x => x).ToArray().Length";

    private const string Linq = "Enumerable.ToArray(Enumerable.Select(a, x => x)).Length";

    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false", "-p:TieredPGO=false",
        "-p:ConcurrentGarbageCollection=false")]
    [InlineData("-p:Configuration=Debug", "-p:TieredCompilation=false", "-p:TieredPGO=false",
        "-p:ConcurrentGarbageCollection=false")]
    public void TheFirstCallsOfManyInstantiationsOfOneGenericSiteAllocateNoMoreInSumThanSystemLinq(
        params string[] properties)
    {
        var (generated, generatedRun) = FreshRuns.Least(Program(Generated), properties);
        var (linq, _) = FreshRuns.Least(Program(Linq), properties);

        Assert.NotEmpty(generatedRun.GeneratedFiles);
        var report = string.Join(
            Environment.NewLine,
            "instantiations " + Types,
            "sum generated " + generated["sum"] + " system.linq " + linq["sum"],
            "largest single first call generated " + generated["largest"] + " system.linq " + linq["largest"],
            "calls of 4096 bytes or more generated " + generated["lumps"] + " system.linq " + linq["lumps"]);
        TestContext.Current.TestOutputHelper?.WriteLine(report);
        Assert.True(generated["sum"] <= linq["sum"], report);
    }

    private static string Program(string chain)
    {
        var text = new StringBuilder();
        text.AppendLine("using System;\nusing System.Linq;\nusing System.Reflection;\n");
        text.AppendLine("var method = typeof(Sites).GetMethod(\"Run\")!;");
        text.AppendLine("var calls = new Func<int>[" + Types + "];");
        text.AppendLine("for (var i = 0; i < calls.Length; i++)");
        text.AppendLine("    calls[i] = (Func<int>)Delegate.CreateDelegate(");
        text.AppendLine("        typeof(Func<int>), method.MakeGenericMethod(Sites.Kinds[i]));");
        text.AppendLine("long sum = 0, largest = 0, lumps = 0;");
        text.AppendLine("for (var i = 0; i < calls.Length; i++)");
        text.AppendLine("{");
        text.AppendLine("    var before = GC.GetAllocatedBytesForCurrentThread();");
        text.AppendLine("    if (calls[i]() != 3) throw new InvalidOperationException(\"wrong\");");
        text.AppendLine("    var bytes = GC.GetAllocatedBytesForCurrentThread() - before;");
        text.AppendLine("    sum += bytes;");
        text.AppendLine("    if (bytes > largest) largest = bytes;");
        text.AppendLine("    if (bytes >= 4096) lumps++;");
        text.AppendLine("}");
        text.AppendLine("Console.WriteLine(\"sum|\" + sum);");
        text.AppendLine("Console.WriteLine(\"largest|\" + largest);");
        text.AppendLine("Console.WriteLine(\"lumps|\" + lumps);");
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
        for (var i = 0; i < Types; i++)
        {
            text.AppendLine("sealed class K" + i + " { }");
        }

        return text.ToString();
    }
}
