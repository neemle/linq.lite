using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class MatchTerminalAllocationTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        long sink = 0;
        for (var n = 0; n < 500; n++) sink += Run.Round();
        long worst = 0, total = 0;
        for (var n = 0; n < 2000; n++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            sink += Run.Round();
            var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            total += bytes;
            if (bytes > worst) worst = bytes;
        }

        Console.WriteLine(worst + " " + total + " " + sink);

        static class Run
        {
            static readonly @ROOT@ Items = @ITEMS@;
            static readonly Func<int, bool> Big = x => x > @BIG@;
            static readonly Func<int, bool> Match = x => x > @MATCH@;
            static readonly Func<int, int> Twice = x => x * 2;

            public static int Round() => @ROUND@;

            @MEMBER@
        }
        """;

    private static readonly (string Name, string Chain)[] Layouts =
    [
        ("where", "a.Where(p)"),
        ("select", "a.Select(f)"),
        ("select-where", "a.Select(f).Where(p)"),
        ("where-select", "a.Where(p).Select(f)"),
    ];

    private static readonly (string Method, bool Takes)[] Forms =
    [
        ("First", true),
        ("FirstOrDefault", true),
        ("Last", true),
        ("LastOrDefault", true),
        ("Single", false),
        ("SingleOrDefault", false),
        ("Single", true),
        ("SingleOrDefault", true),
    ];

    public static TheoryData<string, int, bool, bool> Cases
    {
        get
        {
            var data = new TheoryData<string, int, bool, bool>();
            foreach (var (name, _) in Layouts)
            {
                for (var form = 0; form < Forms.Length; form++)
                {
                    foreach (var overList in new[] { false, true })
                    {
                        data.Add(name, form, overList, false);
                        data.Add(name, form, overList, true);
                    }
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void AFormThatFindsItsAnswerAllocatesNothingAfterWarmUp(
        string layout,
        int form,
        bool overList,
        bool generic)
    {
        var source = Source(Layouts.Single(row => row.Name == layout).Chain, Forms[form], layout, overList, generic);

        var classic = Harness.Classic(source);
        var run = Harness.Run(source);

        Assert.Empty(classic.Diagnostics);
        Assert.Empty(run.Diagnostics);
        Assert.Null(run.Failure);
        Assert.NotEmpty(run.GeneratedSources);
        var expected = classic.Output.Trim().Split(' ');
        var actual = run.Output.Trim().Split(' ');
        Assert.True(Measurement.Of(classic).Total > 0, classic.Output);
        Assert.Equal(expected[2], actual[2]);
        Assert.Equal(new Measurement(0, 0), Measurement.Of(run));
    }

    private static string Source(
        string chain,
        (string Method, bool Takes) form,
        string layout,
        bool overList,
        bool generic)
    {
        var only = form.Method.StartsWith("Single", StringComparison.Ordinal) && !form.Takes;
        var values = only && layout == "select" ? "5" : "1, 2, 3, 4, 5, 6";

        return Program
            .Replace("@ROOT@", overList ? "List<int>" : "int[]", StringComparison.Ordinal)
            .Replace("@ITEMS@", (overList ? "new() { " : "new[] { ") + values + " }", StringComparison.Ordinal)
            .Replace("@BIG@", only ? Only(layout) : "0", StringComparison.Ordinal)
            .Replace("@MATCH@", Matched(form.Method, layout), StringComparison.Ordinal)
            .Replace("@ROUND@", "One(Items, Big, Twice, Match)", StringComparison.Ordinal)
            .Replace("@MEMBER@", Member(chain, form, overList, generic), StringComparison.Ordinal);
    }

    private static string Member(string chain, (string Method, bool Takes) form, bool overList, bool generic)
    {
        var call = chain + "." + form.Method + (form.Takes ? "(q)" : "()");
        var type = generic ? "T" : "int";
        var root = overList ? "List<" + type + ">" : type + "[]";
        var parameters = root + " a, Func<" + type + ", bool> p, Func<" + type + ", " + type + "> f, Func<" + type
            + ", bool> q";
        var result = generic && form.Method.EndsWith("OrDefault", StringComparison.Ordinal) ? "T?" : type;
        return "static " + result + " One" + (generic ? "<T>" : string.Empty) + "(" + parameters + ") => " + call + ";";
    }

    private static string Only(string layout) => layout == "select-where" ? "10" : "5";

    private static string Matched(string method, string layout)
    {
        if (!method.StartsWith("Single", StringComparison.Ordinal))
        {
            return "2";
        }

        return layout == "where" ? "5" : "10";
    }
}
