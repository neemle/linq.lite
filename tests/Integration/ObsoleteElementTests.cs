using System.Text;
using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ObsoleteElementTests
{
    private const string Member = "member";

    private const string Error = "error";

    private const string Pragma = "pragma";

    private const string Program = """
        @FILE@
        using System;
        using System.Collections.Generic;
        using System.Linq;

        #pragma warning disable CS0612
        Chains.Run();
        #pragma warning restore CS0612

        [Obsolete("old"@ERROR@)]
        class Old
        {
        }

        [Obsolete("old"@ERROR@)]
        class Outer
        {
            public class Inner
            {
            }
        }

        [Obsolete("old"@ERROR@, DiagnosticId = "OWN001")]
        class Coded
        {
        }

        [Obsolete("old"@ERROR@)]
        class Pair<T>(T value)
        {
            public T Value => value;
        }

        static class H
        {
            public static void Run<T>(string label, Func<T> go)
            {
                try
                {
                    var value = go();
                    object? shown = value is System.Collections.ICollection items ? "count " + items.Count : value;
                    var text = shown?.ToString();
                    Console.WriteLine(label + " = " + (text ?? "null"));
                }
                catch (Exception e)
                {
                    Console.WriteLine(label + " ! " + e.GetType().FullName + " " + e.Message);
                }
            }
        }

        @MARK@
        static class Chains
        {
        @METHODS@
        }
        """;

    private static readonly string[] Calls =
    [
        "Count()", "Count(x => true)", "Any()", "Any(x => false)", "All(x => true)", "ToList()", "ToArray()",
        "First()", "FirstOrDefault()", "Last()", "LastOrDefault()", "First(x => true)", "FirstOrDefault(x => false)",
        "Last(x => false)", "LastOrDefault(x => true)", "Single()", "SingleOrDefault()", "Single(x => true)",
        "SingleOrDefault(x => false)",
    ];

    private static readonly (string Method, string Type, string Value)[] Elements =
    [
        ("OverOld", "Old", "new Old()"),
        ("OverArray", "Old[]", "new Old[1]"),
        ("OverList", "List<Old>", "new List<Old>()"),
        ("OverNested", "Outer.Inner", "new Outer.Inner()"),
        ("OverCoded", "Coded", "new Coded()"),
        ("OverConstructed", "Pair<int>", "new Pair<int>(1)"),
    ];

    [Theory]
    [InlineData(Member)]
    [InlineData(Error)]
    [InlineData(Pragma)]
    public void AChainOverAnObsoleteTypeWritesNoTypeAndIsIntercepted(string context)
    {
        var methods = new StringBuilder("public static void Run()\n{\nforeach (var n in new[] { 1, 2 })\n{\n");
        foreach (var element in Elements)
        {
            methods.Append(element.Method + "(n);\n");
        }

        methods.Append("}\n}\n");
        foreach (var (method, type, value) in Elements)
        {
            Closed(methods, method, type, value);
        }

        var source = Source(context, methods.ToString());

        var result = Parity.Intercepted(source);

        Assert.Null(result.Failure);
        var entries = ReportReader.Chains(Harness.Report(source).Report).ToList();
        Assert.Equal(Elements.Length * Calls.Length * 2, entries.Count);
        Assert.All(entries, entry => Assert.Equal(Intercepted, (entry.Id, entry.Reason)));
        Assert.Equal(Elements.Length * Calls.Length * 5, Parity.InterceptorCount(result));
    }

    [Theory]
    [InlineData(Member)]
    [InlineData(Error)]
    [InlineData(Pragma)]
    public void AGenericSiteOverAnObsoleteTypeWritesNoTypeAndStaysIntercepted(string context)
    {
        var methods = new StringBuilder("public static void Run()\n{\nforeach (var n in new[] { 1, 2 })\n{\n");
        methods.Append("OverParameter(n, \"a\");\n}\n}\n");
        var links = Generic(methods);

        var result = Parity.Intercepted(Source(context, methods.ToString()));

        Assert.Null(result.Failure);
        Assert.Equal(links, Parity.InterceptorCount(result));
    }

    [Fact]
    public void ACallSiteThatNeverWritesTheObsoleteTypeIsInterceptedToo()
    {
        const string source = """
            using System;
            using System.Linq;

            Console.WriteLine(Source.Items().Where(x => true).Count());
            Console.WriteLine(Source.Items().Select(x => x).Any());

            [Obsolete("old")]
            class Old
            {
            }

            static class Source
            {
            #pragma warning disable CS0618
                public static Old[] Items() => [new Old()];
            #pragma warning restore CS0618
            }
            """;

        var result = Parity.Intercepted(source);

        Assert.Null(result.Failure);
        var entries = ReportReader.Chains(Harness.Report(source).Report).ToList();
        Assert.Equal(2, entries.Count);
        Assert.All(entries, entry => Assert.Equal(Intercepted, (entry.Id, entry.Reason)));
    }

    private static (string, string) Intercepted => (ReportDescriptors.InterceptedId, string.Empty);

    private static string Source(string context, string methods) => Program
        .Replace("@FILE@", context == Pragma ? "#pragma warning disable CS0612, CS0618, OWN001" : string.Empty)
        .Replace("@ERROR@", context == Error ? ", true" : string.Empty)
        .Replace("@MARK@", context == Pragma ? string.Empty : "[Obsolete]")
        .Replace("@METHODS@", methods);

    private static void Closed(StringBuilder methods, string method, string type, string value)
    {
        methods.Append("static void " + method + "(int n)\n{\n");
        methods.Append("var items = new " + type + "[] { " + value + ", " + value + " }[..n];\n");
        methods.Append("var list = new List<" + type + ">(items);\n");
        foreach (var call in Calls)
        {
            Line(methods, method + " array " + call, "items.Where(x => true)." + call);
            Line(methods, method + " list " + call, "list.Where(x => true).Select(x => x)." + call);
        }

        methods.Append("}\n");
    }

    private static int Generic(StringBuilder methods)
    {
        methods.Append("static void OverParameter<T>(int n, T value)\n{\n");
        methods.Append("var items = new Pair<T>[] { new Pair<T>(value), new Pair<T>(value) }[..n];\n");
        methods.Append("var values = new T[] { value, value }[..n];\n");
        foreach (var call in Calls)
        {
            Line(methods, "where " + call, "items.Where(x => true)." + call);
            Line(methods, "select " + call, "items.Select(x => x)." + call);
            Line(methods, "built " + call, "values.Select(x => new Pair<T>(x)).Where(x => true)." + call);
            Line(methods, "concrete " + call, "values.Select(x => new Old()).Where(x => true)." + call);
        }

        methods.Append("}\n");
        return Calls.Length * (2 + 2 + 3 + 3);
    }

    private static void Line(StringBuilder methods, string label, string chain) =>
        methods.Append("H.Run(\"" + label + " \" + n, () => " + chain + ");\n");
}
