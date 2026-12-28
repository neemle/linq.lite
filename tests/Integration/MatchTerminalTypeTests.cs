using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class MatchTerminalTypeTests
{
    private const string Header = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n";

    private const string Runtime = """
        class Box
        {
        }

        readonly record struct Tracked(int Number);

        static class H
        {
            public static void Run<T>(string label, Func<T> go)
            {
                try { Console.WriteLine(label + " = " + (go() is { } value ? value.GetType().Name : "null")); }
                catch (Exception e) { Console.WriteLine(label + " ! " + e.GetType().FullName + " " + e.Message); }
            }
        }

        """;

    private static readonly string[] Calls =
    [
        "First(predicate: x => true)", "FirstOrDefault(predicate: x => true)", "Last(predicate: x => true)",
        "LastOrDefault(predicate: x => true)", "Single()", "SingleOrDefault()", "Single(predicate: x => true)",
        "SingleOrDefault(predicate: x => true)", "First(predicate: x => false)",
        "FirstOrDefault(predicate: x => false)", "Last(predicate: x => false)",
        "LastOrDefault(predicate: x => false)", "Single(predicate: x => false)",
        "SingleOrDefault(predicate: x => false)",
    ];

    private static readonly (string Type, string Value)[] Shaped =
    [
        ("int[,]", "new int[1, 1]"),
        ("int[,,]", "new int[1, 1, 1]"),
        ("int[]", "new int[1]"),
        ("int[][]", "new int[1][]"),
        ("int[]?", "x > 0 ? new int[1] : null"),
        ("string?", "x > 0 ? \"a\" : null"),
        ("(int, string Name)", "(x, \"a\")"),
        ("Func<int, bool>", "y => y > x"),
        ("List<int[,]>", "new List<int[,]>()"),
    ];

    private static readonly (string Type, string Value)[] Declared =
    [
        ("int", "x"),
        ("string", "\"a\""),
        ("Box", "new Box()"),
        ("int?", "x"),
        ("Tracked", "new Tracked(x)"),
    ];

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EveryElementShapeGivesSystemLinqResultAndExceptionForOneAndTwoElements(bool generic)
    {
        var source = Header + Sites(Shaped, generic, annotated: null) + Runtime;

        var result = Parity.Intercepted(source);

        Assert.Null(result.Failure);
        Assert.Equal(2 * Shaped.Length * Calls.Length, Parity.InterceptorCount(result));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void TheResultTypesCompileWithoutAWarningWhereNullableIsEnabledAndDisabled(bool generic, bool enabled)
    {
        var context = enabled ? "#nullable enable\n" : "#nullable disable\n";

        var result = Parity.Intercepted(context + Header + Sites(Declared, generic, annotated: enabled) + Runtime);

        Assert.Null(result.Failure);
        Assert.NotEmpty(result.Output);
    }

    // One chain per partition state behind the Select that makes the element.
    [Theory]
    [InlineData(".Take(1)", true)]
    [InlineData(".Take(1)", false)]
    [InlineData(".Take(1).Where(y => true)", true)]
    [InlineData(".Take(1).Where(y => true)", false)]
    [InlineData(".Where(y => true).Take(1)", true)]
    [InlineData(".Where(y => true).Take(1)", false)]
    [InlineData(".Where(y => true).Skip(1).Select(y => y)", true)]
    [InlineData(".Where(y => true).Skip(1).Select(y => y)", false)]
    public void TheResultTypesOverAPartitionCompileWithoutAWarning(string tail, bool enabled)
    {
        var context = enabled ? "#nullable enable\n" : "#nullable disable\n";

        var result = Parity.Intercepted(
            context + Header + Sites(Declared, generic: false, annotated: enabled, tail) + Runtime);

        Assert.Null(result.Failure);
        Assert.Equal(
            Declared.Length * Calls.Length * (Parity.Links("a" + tail) + 2), Parity.InterceptorCount(result));
    }

    private static string Sites(
        (string Type, string Value)[] elements,
        bool generic,
        bool? annotated,
        string tail = "")
    {
        var calls = new StringBuilder("foreach (var n in new[] { 1, 2 })\n{\n");
        var classes = new StringBuilder();
        var index = 0;
        foreach (var (type, value) in elements)
        {
            foreach (var call in Calls)
            {
                var label = "\"" + type.Replace("\"", string.Empty, StringComparison.Ordinal) + " " + call + " \" + n";
                calls.Append("    H.Run(" + label + ", () => S" + index + ".Go(n));\n");
                classes.Append(generic
                    ? Generic(index, type, value, call, annotated)
                    : Closed(index, type, value, tail + "." + call, annotated));
                index++;
            }
        }

        return calls + "}\n\n" + classes;
    }

    private static string Result(string type, string call, bool? annotated) =>
        annotated switch
        {
            null => "object?",
            true when Defaulting(call) && type is "string" or "Box" => type + "?",
            _ => type,
        };

    private static bool Defaulting(string call) => call.Contains("OrDefault", StringComparison.Ordinal);

    private static string Items => "new[] { 1, 2 }[..n]";

    private static string Closed(int index, string type, string value, string call, bool? annotated) =>
        "static class S" + index + "\n{\n    public static " + Result(type, call, annotated) + " Go(int n)\n"
        + "        => " + Items + ".Select(" + type + " (x) => " + value + ")" + call + ";\n}\n";

    private static string Generic(int index, string type, string value, string call, bool? annotated)
    {
        var result = annotated switch
        {
            null => "object?",
            true when Defaulting(call) => "T?",
            _ => "T",
        };
        return "static class S" + index + "\n{\n"
            + "    static " + result + " Run<T>(int[] a, Func<int, T> f) => a.Select(f)." + call + ";\n\n"
            + "    public static " + Result(type, call, annotated) + " Go(int n)\n"
            + "        => Run(" + Items + ", " + type + " (x) => " + value + ");\n}\n";
    }
}
