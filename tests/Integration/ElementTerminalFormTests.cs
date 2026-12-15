using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ElementTerminalFormTests
{
    private const string Annotated = """
        using System;
        using System.Linq;

        string?[] words = { "a", null, "bb" };
        Console.WriteLine(words.Select(x => x).Where(x => x is not null).Contains(null));
        Console.WriteLine(words.Select(string? (x) => x).Contains("bb"));
        Console.WriteLine(words.Select(string? (x) => x).ElementAt(1) is null);
        Console.WriteLine(words.Where(x => true).Select(x => x?.Length).ElementAtOrDefault(2));
        Console.WriteLine(words.Select(x => x).Select(x => x).Contains(null));
        """;

    private const string Plain = """
        using System;
        using System.Linq;

        #nullable disable
        string[] words = { "a", null, "bb" };
        Console.WriteLine(words.Select(x => x).Where(x => x != null).Contains(null));
        Console.WriteLine(words.Select(x => x).Contains("bb"));
        Console.WriteLine(words.Select(x => x).ElementAt(1) == null);
        Console.WriteLine(words.Where(x => true).Select(x => x).ElementAtOrDefault(5) == null);
        Console.WriteLine(words.Select(x => x).Select(x => x).Contains(null));
        """;

    private const string TupleNames = """
        using System;
        using System.Linq;

        var numbers = new[] { 1, 2, 3 };
        Console.WriteLine(numbers.Select(x => (Left: x, Right: x + 1)).Select(p => (Low: p.Left, High: p.Right))
            .Contains((2, 3)));
        Console.WriteLine(numbers.Select(x => (Left: x, Right: x + 1)).Select(p => (Low: p.Left, High: p.Right))
            .Contains((Low: 9, High: 9)));
        Console.WriteLine(numbers.Select(x => (Left: x, Right: x + 1)).Select(p => (Low: p.Left, High: p.Right))
            .ElementAt(1));
        Console.WriteLine(numbers.Select(x => (Left: x, Right: x + 1)).Where(p => p.Left > 1)
            .ElementAtOrDefault(7));
        Console.WriteLine(Run(numbers));

        static bool Run<T>(T[] values) =>
            values.Select(x => (First: x, Second: x)).Select(p => p.First).Contains(default!);
        """;

    private const string Elements = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var indexes = new[] { new Index(1), new Index(2), new Index(3, true) };
        Console.WriteLine(indexes.Where(x => true).Contains(new Index(2)));
        Console.WriteLine(indexes.Select(x => x).ElementAt(2));
        Console.WriteLine(indexes.Select(x => x).ElementAtOrDefault(7));
        var predicates = new Func<int, bool>[] { x => x > 1, x => x > 2 };
        Console.WriteLine(predicates.Where(p => true).Contains(predicates[1]));
        Console.WriteLine(predicates.Select(p => p).Contains(x => true));
        Console.WriteLine(predicates.Where(p => true).ElementAt(1)(3));
        Console.WriteLine(predicates.Select(p => p).ElementAtOrDefault(4) is null);
        var functions = new List<Func<int, int>> { x => x + 1, x => x + 2 };
        Console.WriteLine(functions.Where(f => true).ElementAt(1)(1));
        Console.WriteLine(functions.Select(f => f).Select(f => f).Contains(functions[0]));
        """;

    private const string Names = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var array = new[] { 1, 2, 3 };
        Console.WriteLine(array.Where(x => x > 1).Contains(3));
        Console.WriteLine(array.Select(x => x + 1).ElementAtOrDefault(1));
        try { Console.WriteLine(array.Select(x => x).Where(x => true).ElementAt(9)); }
        catch (System.ArgumentOutOfRangeException e) { Console.WriteLine(e.ParamName); }
        try { Console.WriteLine(new List<int>().Select(x => x).ElementAt(0)); }
        catch (System.ArgumentOutOfRangeException e) { Console.WriteLine(e.ParamName); }
        Console.WriteLine(Run.Of(array));

        static class Run
        {
            public static bool Of<T>(T[] values) => values.Select(x => x).Where(x => true).Contains(values[0]);
        }

        class EqualityComparer<T>
        {
        }

        class EqualityComparer
        {
        }

        class ArgumentOutOfRangeException
        {
        }

        class IEqualityComparer<T>
        {
        }
        """;

    private const string Once = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var array = new[] { 1, 2, 3, 4 };
        var list = new List<int>(array);
        var count = 0;
        for (var round = 0; round < 3; round++)
        {
            Show(() => array.Where(x => Log("w", x) > 1).Select(x => Log("s", x)).ElementAt(Next(1)));
            Show(() => list.Where(x => Log("w", x) > 1).Select(x => Log("s", x)).Contains(Next(3)));
            Show(() => list.Select(x => Log("s", x)).Select(x => Log("t", x)).ElementAtOrDefault(Next(0)));
            Show(() => array.Select(x => Log("s", x)).Where(x => Log("w", x) > 0).ElementAt(Boom(round)));
            Show(() => array.Where(x => Log("w", x) > 1).Select(x => Log("s", x)).Contains(Boom(round)));
        }

        int Next(int value)
        {
            count++;
            Console.WriteLine("argument " + count);
            return value;
        }

        static int Boom(int round)
        {
            Console.WriteLine("boom " + round);
            return round == 1 ? throw new InvalidOperationException("boom") : 2;
        }

        static int Log(string tag, int value)
        {
            Console.WriteLine(tag + value);
            return value;
        }

        static void Show<T>(Func<T> go)
        {
            try { Console.WriteLine("= " + go()); }
            catch (Exception e) { Console.WriteLine("! " + e.GetType().Name); }
        }
        """;

    private static readonly (string Source, int Links)[] Programs =
    [
        (Annotated, 13), (Plain, 13), (TupleNames, 15), (Elements, 19), (Names, 12), (Once, 15),
    ];

    public static TheoryData<int> Cases => [.. Enumerable.Range(0, Programs.Length)];

    [Theory]
    [MemberData(nameof(Cases))]
    public void ChainsOfTheNewTerminalsOverEveryKindOfElementAreInterceptedAndAnswerAsSystemLinq(int program)
    {
        var (source, links) = Programs[program];

        var result = Parity.Intercepted(source);

        Assert.Null(result.Failure);
        Assert.Equal(links, Parity.InterceptorCount(result));
    }

    [Fact]
    public void AnArgumentIsEvaluatedOnceAndAThrowingOneRunsNoStageLambda()
    {
        var result = Parity.Intercepted(Once);

        var lines = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(9, lines.Count(line => line.StartsWith("argument ", StringComparison.Ordinal)));
        var thrown = Array.IndexOf(lines, "! InvalidOperationException");
        Assert.True(thrown > 0);
        Assert.StartsWith("boom", lines[thrown - 1], StringComparison.Ordinal);
    }

    [Fact]
    public void TheOverloadsOfTheComparerAndTheIndexTypeStayClassicAndAreReportedRefused()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            var array = new[] { 1, 2, 3 };
            Console.WriteLine(array.Where(x => x > 0).Contains(2, EqualityComparer<int>.Default));
            Console.WriteLine(array.Select(x => x).ElementAt(^1));
            Console.WriteLine(array.Select(x => x).ElementAtOrDefault(^5));
            Console.WriteLine(array.Where(x => x > 0).FirstOrDefault(7));
            """;

        var result = Parity.Untouched(source);
        var report = ReportReader.Chains(Harness.Report(source).Report);

        Assert.Null(result.Failure);
        Assert.Equal(4, report.Length);
        Assert.All(report, entry => Assert.Equal(LinqLite.Generator.ReportDescriptors.RefusedId, entry.Id));
        Assert.All(report, entry => Assert.Equal("LinkOutsideUnitTable", entry.Reason));
        Assert.Equal(
            ["Contains", "ElementAt", "ElementAtOrDefault", "FirstOrDefault"],
            report.Select(entry => entry.Link).ToArray());
    }
}
