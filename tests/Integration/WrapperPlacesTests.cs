using Xunit;

namespace LinqLite.Integration.Tests;

// ElementAt and Contains over Append, Prepend and Concat: which part is skipped by its count, which is enumerated, and
// in which order the parts are compared, are those of the reference's classes.
public sealed class WrapperPlacesTests
{
    private static readonly string[] Places =
    [
        "ElementAt(-1)", "ElementAt(0)", "ElementAt(1)", "ElementAt(2)", "ElementAt(5)", "ElementAtOrDefault(1)",
        "ElementAtOrDefault(3)", "ElementAtOrDefault(6)", "ElementAtOrDefault(9)", "ElementAt(int.MinValue)",
        "ElementAtOrDefault(int.MaxValue)",
    ];

    private static readonly string[] Searches =
        ["Contains(5)", "Contains(6)", "Contains(100)", "Contains(201)", "Contains(22)", "Contains(-1)"];

    // Every comparison is written down, so the order of the parts shows.
    private const string Compared = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var a = new[] { new Seen(1), new Seen(2) };
        var list = new List<Seen> { new(3), new(4) };
        foreach (var value in new[] { 1, 2, 3, 4, 7, 8, 9, 99 })
        {
            var asked = new Seen(value);
            Row(() => a.Append(new Seen(7)).Contains(asked));
            Row(() => list.Prepend(new Seen(7)).Contains(asked));
            Row(() => a.Append(new Seen(7)).Prepend(new Seen(8)).Append(new Seen(9)).Contains(asked));
            Row(() => a.Concat(list).Contains(asked));
            Row(() => a.Append(new Seen(7)).Concat(new Seen[] { }).Prepend(new Seen(8)).Contains(asked));
            Row(() => list.Concat(a).Concat(new Seen[] { }).Concat(list).Contains(asked));
            Row(() => a.Concat(list).Concat(a).Concat(list).Contains(asked));
            Row(() => a.Where(x => x.Number > 1).Append(new Seen(7)).Concat(list).Contains(asked));
            Row(() => a.Concat(list).Where(x => x.Number > 1).Prepend(new Seen(8)).Contains(asked));
            Row(() => a.Concat(list).Select(x => new Seen(x.Number + 6)).Contains(asked));
        }

        string?[] words = { "a", null };
        Console.WriteLine(words.Append("b").Contains(null) + " " + words.Take(1).Append(null).Contains(null));
        Console.WriteLine(new List<string?>().Concat(words).Contains(null) + " " + words.Append(null).ElementAt(1));

        static void Row(Func<bool> go) => Console.WriteLine(" " + go());

        sealed class Seen(int number) : IEquatable<Seen>
        {
            public int Number => number;

            public bool Equals(Seen? other)
            {
                Console.Write(number + "=" + other?.Number + " ");
                return other is not null && other.Number == number;
            }

            public override bool Equals(object? other) => Equals(other as Seen);

            public override int GetHashCode() => number;
        }
        """;

    // A list a lambda changes: the part a Concat has counted is asked for its element afterwards.
    private const string Changed = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        foreach (var index in new[] { 0, 1, 3, 4, 6 })
        {
            Row(list => list.Where(x => Grown(list, x) > 1).Append(7).ElementAt(index));
            Row(list => list.Where(x => Grown(list, x) > 1).Prepend(7).ElementAt(index));
            Row(list => list.Select(x => Grown(list, x)).Append(7).ElementAt(index));
            Row(list => list.Select(x => Grown(list, x)).Concat(list).ElementAt(index));
            Row(list => list.Where(x => Grown(list, x) > 1).Concat(list).ElementAt(index));
            Row(list => list.Append(7).Select(x => Grown(list, x)).ElementAt(index));
            Row(list => list.Append(7).Where(x => Grown(list, x) > 1).Contains(index + 5) ? 1 : 0);
        }

        static int Grown(List<int> list, int x)
        {
            if (list.Count < 6) list.Add(x);
            return x;
        }

        static void Row(Func<List<int>, int> go)
        {
            var list = new List<int> { 1, 2, 3 };
            try { Console.Write(go(list)); }
            catch (Exception e) { Console.Write(e.GetType().Name + " " + (e as ArgumentException)?.ParamName); }
            Console.WriteLine(" " + list.Count);
        }
        """;

    public static TheoryData<string> Chains => new(
    [
        "A,P,C,L,AA,PP,AP,CC,LCL",
        "WA,WP,SA,SP,WAA,WPP,SPA,KA,KP,TPP",
        "WC,WL,SC,SL,WCC,SLL,SCL,KC,KLL,WE,SE",
        "WSA,WSPP,SWA,WSC,SWLC,KSA,WKA,WKPP,WKSC,WTC",
        "CA,CP,AC,PC,CAA,PPC,WAC,WPPC,SAC,SAAC,CAC,WCAC",
        "AW,PW,CW,LW,AS,PS,CS,LS,AWS,CSW,CCS",
        "AWA,AWPP,CSA,CSPP,WAW,WAS,SPS,CSC,AWCC,ASAC",
        "KAA,TAP,KSAA,SCSC,SCPC,KCSC,SCPCSC,KLSPL,TCPLSC",
    ]);

    [Theory]
    [MemberData(nameof(Chains))]
    public void AnElementIsReachedAsTheClassesOfSystemLinqReachIt(string chains) => Same(chains, Places);

    [Theory]
    [MemberData(nameof(Chains))]
    public void AValueIsSearchedAsTheClassesOfSystemLinqSearchIt(string chains) => Same(chains, Searches);

    [Theory]
    [InlineData(Compared)]
    [InlineData(Changed)]
    public void TheOrderOfTheComparisonsAndAChangedListAreThoseOfSystemLinq(string program) =>
        Parity.Intercepted(program);

    private static void Same(string chains, string[] terminals)
    {
        var written = chains.Split(',');
        var source = WrapperTracePrograms.Source(written, terminals);

        Parity.Intercepted(source);

        var entries = ReportReader.Chains(Harness.Report(source).Report);
        Assert.Equal(written.Length * 2 * terminals.Length, entries.Count(entry => entry.Reason.Length == 0));
    }
}
