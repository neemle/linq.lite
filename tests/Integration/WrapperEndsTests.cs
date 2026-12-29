using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

// Any, First and Last with their OrDefault forms over Append, Prepend and Concat: each class of the reference asks its
// source its own way, so the calls of the lambdas tell one from the other.
public sealed class WrapperEndsTests
{
    private static readonly string[] Ends = ["Any()", "First()", "FirstOrDefault()", "Last()", "LastOrDefault()"];

    // Several items enumerate the source: a list a lambda changes fails there and not under a single item.
    private const string Changed = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        Row(list => list.Where(x => Grown(list, x) > 1).Append(7).First());
        Row(list => list.Where(x => Grown(list, x) > 1).Append(7).Append(8).First());
        Row(list => list.Where(x => Grown(list, x) > 9).Append(7).Append(8).First());
        Row(list => list.Where(x => Grown(list, x) > 0).Append(7).Append(8).Last());
        Row(list => list.Where(x => Grown(list, x) > 0).Prepend(7).Prepend(8).Last());
        Row(list => list.Where(x => Grown(list, x) > 0).Prepend(7).Last());
        Row(list => list.Select(x => Grown(list, x)).Append(7).Prepend(8).Last());
        Row(list => list.Append(5).Where(x => Grown(list, x) > 9).FirstOrDefault());
        Row(list => list.Concat(list).Where(x => Grown(list, x) > 0).LastOrDefault());

        static int Grown(List<int> list, int x)
        {
            if (list.Count < 6) list.Add(x);
            return x;
        }

        static void Row(Func<List<int>, int> go)
        {
            var list = new List<int> { 1, 2, 3 };
            try { Console.Write(go(list)); }
            catch (Exception e) { Console.Write(e.GetType().Name); }
            Console.WriteLine(" " + list.Count);
        }
        """;

    // A window asks a List<T> subclass through IList<T>, so what the subclass answers there decides.
    private const string Subclass = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        List<int> own = new Own { 1, 2, 3 };
        Console.WriteLine(own.Skip(1).Append(7).First() + " " + own.Skip(1).Prepend(7).Last());
        Console.WriteLine(own.Skip(1).Append(7).Append(8).First() + " " + own.Skip(3).Append(7).First());
        Console.WriteLine(own.Take(9).Concat(new[] { 5 }).ElementAt(3) + " " + own.Skip(3).Concat(new[] { 5 }).First());
        Console.WriteLine(own.Skip(3).Prepend(7).ElementAt(1) + " " + own.Take(9).Append(6).Contains(40));
        Console.WriteLine(own.Take(9).Append(6).Any() + " " + own.Take(9).Append(6).ToArray().Length);

        sealed class Own : List<int>, IList<int>
        {
            int ICollection<int>.Count => Count + 1;

            int IList<int>.this[int index]
            {
                get => index == Count ? 40 : this[index];
                set => this[index] = value;
            }
        }
        """;

    private const string Values = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var a = new object();
        var b = new object();
        var one = new List<object?> { a };
        object?[] none = { };
        Console.WriteLine(ReferenceEquals(one.Append(b).First(), a) + " " + ReferenceEquals(one.Append(b).Last(), b));
        Console.WriteLine(ReferenceEquals(one.Prepend(b).First(), b) + " " + ReferenceEquals(one.Prepend(b).Last(), a));
        Console.WriteLine(ReferenceEquals(one.Concat(new[] { b }).Last(), b));
        Console.WriteLine(none.Append(null).First() is null);
        for (var round = 0; round < 2; round++)
        {
            Row(() => none.Concat(none).First());
            Row(() => new List<int>().Concat(new List<int>()).Last());
            Row(() => new List<int>().Concat(new List<int>()).FirstOrDefault());
            Row(() => new List<int>().Concat(new List<int>()).Any());
            Row(() => new[] { 1 }.Where(x => x > 1).Concat(new List<int>()).Last());
            Row(() => new[] { 1 }.Where(x => x > 1).Concat(new List<int> { 4 }).First());
        }

        static void Row(Func<object?> go)
        {
            try { Console.WriteLine(go()); }
            catch (Exception e) { Console.WriteLine(e.GetType().Name + " " + e.Message); }
        }
        """;

    public static TheoryData<string> Chains => new(
    [
        "A,P,C,L,AA,PP,AP,PA,CC,LC",
        "WA,WP,SA,SP,WAA,WPP,WAP,SAA,SPP",
        "WC,WL,SC,SL,WCC,SLL,SCL,WE,SE",
        "WSA,WSPP,SWA,SWAA,WSC,SWLC,KA,KPP,KC,TLL",
        "KSA,KSPP,WKA,WKAA,WKPP,WKSA,WKSPP,WTC,TWPP",
        "CA,CP,AC,PC,CAA,APC,WAC,WPPC,SAC,SAAC,WCA,WCPP",
        "AW,PW,CW,LW,AS,PS,CS,LS,AAS,CCS,AWS,CSW,LSS",
        "AWA,AWPP,CSA,CSPP,WAW,WAS,SPS,WPPS,CSC,AWCC,ASAA,EWP",
        "KAA,TAA,TAP,KSAA,KASAA,TCSAA,KAAS,KCAA",
    ]);

    [Theory]
    [MemberData(nameof(Chains))]
    public void TheEndsAskEachPartAsTheClassOfSystemLinqDoes(string chains)
    {
        var written = chains.Split(',');
        var source = WrapperTracePrograms.Source(written, Ends);

        Parity.Intercepted(source);

        var entries = ReportReader.Chains(Harness.Report(source).Report);
        Assert.Equal(written.Length * 2 * Ends.Length, entries.Count(entry => entry.Reason.Length == 0));
    }

    [Theory]
    [InlineData(Changed)]
    [InlineData(Subclass)]
    [InlineData(Values)]
    public void AChangedListAnEmptyChainAndTheObjectsAreAnsweredAsBySystemLinq(string program) =>
        Parity.Intercepted(program);

    // Concat with an empty array is its other side in the reference: a window, which it reads and scans as a list.
    [Fact]
    public void AnEmptyArrayBehindAWindowLeavesTheWindowToAnswerAsInSystemLinq() => Parity.Intercepted("""
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var array = new[] { 3, 4, 5, 6, 7 };
        var list = new List<int>(array);
        var none = Array.Empty<int>();
        List<int> own = new Own { 3, 4, 5 };

        Row(() => list.Skip(1).Concat(none).Last(x => Odd(x)));
        Row(() => list.Skip(1).Concat(none).LastOrDefault(x => Odd(x)));
        Row(() => array.Take(3).Concat(none).Concat(none).Last(x => Odd(x)));
        Row(() => array.Skip(1).Take(3).Concat(none).LastOrDefault(x => Odd(x)));
        Row(() => list.Concat(none).Last(x => Odd(x)));
        Row(() => list.Skip(1).Concat(array).Last(x => Odd(x)));
        Row(() => own.Skip(1).Concat(none).Single());
        Row(() => own.Skip(2).Concat(none).SingleOrDefault());
        Row(() => own.Skip(1).Concat(none).ElementAt(1));
        Row(() => own.Skip(1).Concat(none).ElementAtOrDefault(9));

        static bool Odd(int x)
        {
            Console.Write(x + " ");
            return x % 2 != 0;
        }

        static void Row(Func<int> go)
        {
            try { Console.WriteLine(go()); }
            catch (Exception e) { Console.WriteLine(e.GetType().Name); }
        }

        sealed class Own : List<int>, IList<int>
        {
            int ICollection<int>.Count
            {
                get
                {
                    Console.Write("count ");
                    return Count;
                }
            }

            int IList<int>.this[int index]
            {
                get
                {
                    Console.Write("at" + index + " ");
                    return this[index];
                }
                set => this[index] = value;
            }
        }
        """);

    // An item that answers leaves nothing behind it: the text after a sure answer would not be reachable.
    [Theory]
    [InlineData("WP", TerminalKind.First)]
    [InlineData("WA", TerminalKind.Last)]
    [InlineData("WA", TerminalKind.First)]
    public void AnAnswerThatIsSureIsTheLastStatement(string links, TerminalKind kind)
    {
        var text = Emitter.Emit(EmitterPlans.Build(links, kind)).Render();

        Assert.DoesNotContain("throw Failures.NoElements()", text, StringComparison.Ordinal);
    }
}
