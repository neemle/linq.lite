using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class GenericElementAtMessageTests
{
    private static readonly string[] Layouts =
        ["", ".Where(p)", ".Select(f)", ".Where(p).Select(f)", ".Select(f).Where(p)", ".Select(f).Select(f)",
            ".Select(f).Where(p).Select(f)", ".Select(f).Select(f).Select(f).Where(p)"];

    private static readonly string[] Methods = ["ElementAt", "ElementAtOrDefault"];

    private static readonly int[] Indexes = [int.MinValue, -1, 0, 1, 2, 9, int.MaxValue];

    private static string Program()
    {
        var text = new StringBuilder("using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n");
        text.Append("int[][] data = { new int[0], new[] { 1 }, new[] { 1, 2, 3 } };\n");
        text.Append("foreach (var values in data)\nforeach (var index in new[] { "
            + string.Join(", ", Indexes) + " })\n{\n");
        text.Append("    var list = new List<int>(values);\n");
        foreach (var method in Methods)
        {
            foreach (var layout in Layouts.Where(layout => layout.Length > 0))
            {
                var label = method + layout;
                text.Append("    T.Run(\"array " + label + "\", values, index, () => G.A" + Name(method, layout)
                    + "(values, x => x + 1, x => x > 1, index));\n");
                text.Append("    T.Run(\"list " + label + "\", values, index, () => G.L" + Name(method, layout)
                    + "(list, x => x + 1, x => x > 1, index));\n");
            }
        }

        return text.Append("}\n\n").Append(Generics()).Append(Support).ToString();
    }

    private static string Name(string method, string layout) =>
        method + string.Concat(layout.Split('.', StringSplitOptions.RemoveEmptyEntries).Select(link => link[..1]));

    private static string Generics()
    {
        var text = new StringBuilder("static class G\n{\n");
        foreach (var method in Methods)
        {
            foreach (var layout in Layouts.Where(layout => layout.Length > 0))
            {
                var name = Name(method, layout);
                var bang = method == "ElementAtOrDefault" ? "!" : string.Empty;
                text.Append("    public static R A" + name + "<R>(R[] a, Func<R, R> f, Func<R, bool> p, int index) =>\n"
                    + "        a" + layout + "." + method + "(index)" + bang + ";\n\n");
                text.Append("    public static R L" + name
                    + "<R>(List<R> a, Func<R, R> f, Func<R, bool> p, int index) =>\n"
                    + "        a" + layout + "." + method + "(index)" + bang + ";\n\n");
            }
        }

        return text.Append("}\n\n").ToString();
    }

    private const string Support = """
        static class T
        {
            public static void Run<R>(string label, int[] values, int index, Func<R> go)
            {
                var shown = label + " [" + string.Join(",", values) + "] " + index + " = ";
                try { Console.WriteLine(shown + go()); }
                catch (Exception e)
                {
                    Console.WriteLine(shown + e.GetType().FullName + " | " + (e as ArgumentException)?.ParamName
                        + " | " + e.Message);
                }
            }
        }
        """;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AGenericElementAtThatFindsNothingHasTheTypeParamNameAndMessageOfSystemLinqInBothResourceModes(
        bool resourceKeys)
    {
        var mode = "-p:UseSystemResourceKeys=" + (resourceKeys ? "true" : "false");

        var classic = ConsumerBuild.Run(Program(), mode, "-p:LinqLiteEnabled=false");
        var generated = ConsumerBuild.Run(Program(), mode, "-p:LinqLiteEnabled=true");

        Assert.True(classic.ExitCode == 0, classic.BuildLog + classic.Output);
        Assert.True(generated.ExitCode == 0, generated.BuildLog + generated.Output);
        Assert.Empty(classic.GeneratedFiles);
        Assert.NotEmpty(generated.GeneratedFiles);
        Assert.Contains(generated.GeneratedFiles, text => text.Contains("Carrier<T0, T1>", StringComparison.Ordinal));
        Assert.Equal(Compared(classic.Output, resourceKeys), Compared(generated.Output, resourceKeys));
        var thrown = generated.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Where(line => line.Contains("System.ArgumentOutOfRangeException", StringComparison.Ordinal))
            .ToList();
        Assert.NotEmpty(thrown);
        Assert.All(thrown, line => Assert.Contains("| index |", line, StringComparison.Ordinal));
        var messages = thrown.Select(line => line.Split(" | ")[2]).Distinct().ToList();
        Assert.Equal(2, messages.Count);
        Assert.All(
            thrown.Where(line => !OverAnEmptyArray(line)).Select(line => line.Split(" | ")[2]),
            message => Assert.Equal(resourceKeys, message.StartsWith("Arg", StringComparison.Ordinal)));
    }

    private static IEnumerable<string> Compared(string output, bool resourceKeys) => output
        .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
        .Select(line => resourceKeys && OverAnEmptyArray(line)
            ? line[..line.LastIndexOf(" | ", StringComparison.Ordinal)]
            : line);

    private static bool OverAnEmptyArray(string line) =>
        !line.StartsWith("list ", StringComparison.Ordinal)
        && line.Contains(" [] ", StringComparison.Ordinal)
        && line.Contains("ArgumentOutOfRangeException", StringComparison.Ordinal);
}
