using Xunit;

namespace LinqLite.Integration.Tests;

// ToArray over Append, Prepend and Concat: sized where the reference's class knows the count, buffered elsewhere, and
// an operand is counted and copied at the moments the reference does it.
public sealed class WrapperToArrayTests
{
    private const string Changed = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        foreach (var which in new[] { 0, 1 })
        {
            Row(which, (a, b, go) => a.Where(x => go(x) > 0).Concat(b).ToArray());
            Row(which, (a, b, go) => a.Select(x => go(x)).Concat(b).ToArray());
            Row(which, (a, b, go) => a.Select(x => go(x)).Concat(b).Concat(b).ToArray());
            Row(which, (a, b, go) => a.Select(x => go(x)).Append(7).ToArray());
            Row(which, (a, b, go) => a.Skip(1).Select(x => go(x)).Append(7).ToArray());
            Row(which, (a, b, go) => a.Skip(1).Select(x => go(x)).Append(7).Prepend(8).Append(9).ToArray());
            Row(which, (a, b, go) => a.Concat(b).Select(x => go(x)).ToArray());
            Row(which, (a, b, go) => a.Select(x => go(x)).Append(6).Concat(b).Append(7).ToArray());
        }

        static void Row(int which, Func<List<int>, List<int>, Func<int, int>, int[]> run)
        {
            var (a, b) = (new List<int> { 1, 2, 3 }, new List<int> { 8, 9 });
            var calls = 0;
            int Go(int x)
            {
                if (++calls < 3) (which == 0 ? a : b).Add(x);
                return x;
            }

            try { Console.Write(string.Join(",", run(a, b, Go))); }
            catch (Exception e) { Console.Write(e.GetType().Name); }
            Console.WriteLine(" " + which + " " + calls + " " + a.Count + " " + b.Count);
        }
        """;

    private const string Results = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var one = new object();
        object?[] array = { one, null };
        var list = new List<object?>(array);
        object?[] none = { };
        Console.WriteLine(ReferenceEquals(array.Concat(new List<object?>()).ToArray(), array));
        Console.WriteLine(array.Append(one).ToArray().SequenceEqual(new[] { one, null, one }));
        Console.WriteLine(list.Prepend(null).Concat(array).ToArray()
            .SequenceEqual(new[] { null, one, null, one, null }));
        Console.WriteLine(new List<int>().Concat(new List<int>()).ToArray().Length);
        Console.WriteLine(new List<int>().Concat(new List<int>()).Concat(new List<int>()).ToArray().Length);
        Console.WriteLine(new List<int>().Concat(new List<int>()).Select(x => "a").ToArray().Length);
        Console.WriteLine(array.Append(null).ToArray().GetType());
        Console.WriteLine(new string[] { "a" }.Append("b").ToArray().GetType());
        object[] covariant = new string[] { "a" };
        Console.WriteLine(covariant.Append(1).ToArray().GetType());
        Console.WriteLine(covariant.Concat(covariant).ToArray().GetType());
        for (var round = 0; round < 2; round++)
        {
            var made = list.Append(round).ToArray();
            Console.WriteLine(ReferenceEquals(made, list.Append(round).ToArray()) + " " + made.Length);
        }

        var most = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;
        if (most < 6L << 30)
        {
            Console.WriteLine("skipped: under 6 GB of memory");
            return;
        }

        var big = new byte[1 << 30];
        Row(() => big.Concat(big).ToArray().Length);
        Row(() => big.Concat(new byte[1]).Concat(big).ToArray().Length);
        big = new byte[Array.MaxLength];
        Row(() => big.Concat(new byte[56]).Append((byte)1).ToArray().Length);

        static void Row(Func<int> go)
        {
            try { Console.WriteLine(go()); }
            catch (Exception e) { Console.WriteLine(e.GetType().Name); }
        }
        """;

    public static TheoryData<string> Chains => new(
    [
        "A,P,C,L,AA,PP,APA,CC,LCL",
        "WA,WP,SA,SP,WAAP,SPA,KA,TPP,KSA",
        "WC,WL,SC,SL,WCC,SLL,KC,KLC,WE,SE,EE",
        "WSPP,SWA,WSC,SWLC,WKA,WKPP,WKSC,KSL,KSLL",
        "CA,CP,AC,PC,CAA,PPC,WAC,WPPC,SAC,SCA,CAC,WCAC,KCAP",
        "AW,PW,CW,LW,AS,PS,CS,LS,AWS,CSW,CCS,KAS,WAS",
        "AWA,CSA,CSPP,WAW,SPS,CSC,CSCC,AWCC,ASACA,KSAPSC",
    ]);

    [Theory]
    [MemberData(nameof(Chains))]
    public void TheElementsAndTheCallsAreThoseOfSystemLinq(string chains)
    {
        var written = chains.Split(',');
        var source = WrapperTracePrograms.Source(written, ["ToArray()"]);

        Parity.Intercepted(source);

        var entries = ReportReader.Chains(Harness.Report(source).Report);
        Assert.Equal(written.Length * 2, entries.Count(entry => entry.Reason.Length == 0));
    }

    [Theory]
    [InlineData(Changed)]
    [InlineData(Results)]
    public void AChangedListTheResultAndAnOverflowAreThoseOfSystemLinq(string program) => Parity.Intercepted(program);
}
