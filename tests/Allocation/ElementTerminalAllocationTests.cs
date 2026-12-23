using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ElementTerminalAllocationTests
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

        @TYPES@

        static class Run
        {
            static readonly @ROOT@ Items = @ITEMS@;
            static readonly Func<@T@, bool> Keep = x => true;
            static readonly Func<@T@, @T@> Same = x => x;
            static readonly @T@ Wanted = @WANTED@;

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
        ("select-select", "a.Select(f).Select(f)"),
        ("where-select-where", "a.Where(p).Select(f).Where(p)"),
        ("select-select-where", "a.Select(f).Select(f).Where(p)"),
    ];

    private static readonly (string Method, string Argument, bool Boolean)[] Forms =
    [
        ("ElementAt", "2", false),
        ("ElementAt", "0", false),
        ("ElementAtOrDefault", "3", false),
        ("ElementAtOrDefault", "99", false),
        ("ElementAtOrDefault", "-1", false),
        ("Contains", "value", true),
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
    public void AnAnswerAllocatesNothingAfterWarmUpInAnyLayout(string layout, int form, bool overList, bool generic)
    {
        var source = Source(Layouts.Single(row => row.Name == layout).Chain, Forms[form], overList, generic, "int");

        var classic = Harness.Classic(source);
        var run = Harness.Run(source);

        Assert.Empty(classic.Diagnostics);
        Assert.Empty(run.Diagnostics);
        Assert.Null(run.Failure);
        Assert.NotEmpty(run.GeneratedSources);
        Assert.Equal(classic.Output.Trim().Split(' ')[2], run.Output.Trim().Split(' ')[2]);
        Assert.Equal(new Measurement(0, 0), Measurement.Of(run));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AStructWithoutAnEqualityOfItsOwnCostsNoMoreThanSystemLinq(bool generic)
    {
        var layouts = Layouts.Where(row => row.Name is "where" or "select" or "select-select");
        foreach (var layout in layouts)
        {
            var source = Source(layout.Chain, Forms[^1], false, generic, "Plain");

            var classic = Harness.Classic(source);
            var run = Harness.Run(source);

            Assert.Empty(run.Diagnostics);
            Assert.Null(run.Failure);
            Assert.NotEmpty(run.GeneratedSources);
            Assert.Equal(classic.Output.Trim().Split(' ')[2], run.Output.Trim().Split(' ')[2]);
            Assert.True(Measurement.Of(run).Total <= Measurement.Of(classic).Total, layout.Name);
        }
    }

    private static string Source(
        string chain,
        (string Method, string Argument, bool Boolean) form,
        bool overList,
        bool generic,
        string element)
    {
        var values = element == "int" ? "1, 2, 3, 4, 5, 6" : "new(1), new(2), new(3), new(4), new(5), new(6)";
        var items = (overList ? "new() { " : "new " + element + "[] { ") + values + " }";
        return Program
            .Replace("@TYPES@", element == "int" ? string.Empty : "readonly struct Plain(int v) { public int V => v; }")
            .Replace("@T@", element)
            .Replace("@ROOT@", overList ? "List<" + element + ">" : element + "[]")
            .Replace("@ITEMS@", items)
            .Replace("@WANTED@", element == "int" ? "6" : "new(6)")
            .Replace("@ROUND@", Round(element, form.Boolean))
            .Replace("@MEMBER@", Member(chain, form, overList, generic, element));
    }

    private static string Member(
        string chain,
        (string Method, string Argument, bool Boolean) form,
        bool overList,
        bool generic,
        string element)
    {
        var type = generic ? "T" : element;
        var root = overList ? "List<" + type + ">" : type + "[]";
        var parameters = root + " a, Func<" + type + ", bool> p, Func<" + type + ", " + type + "> f, " + type
            + " value";
        var argument = form.Method == "Contains" ? "value" : form.Argument;
        var orDefault = generic && form.Method.EndsWith("OrDefault", StringComparison.Ordinal);
        var result = form.Boolean ? "bool" : orDefault ? "T?" : type;
        return "static " + result + " One" + (generic ? "<T>" : string.Empty) + "(" + parameters + ") => "
            + chain + "." + form.Method + "(" + argument + ");";
    }

    private static string Round(string element, bool boolean)
    {
        const string Call = "One(Items, Keep, Same, Wanted)";
        return boolean ? Call + " ? 1 : 0" : element == "int" ? Call : Call + ".V";
    }
}
