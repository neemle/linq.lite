using LinqLite.Emit;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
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

    private const string PastTheEnd = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] array = { 3, -2 };
        int[] none = { };
        var list = new List<int> { 3, -2 };
        object[] covariant = new string[] { "a", "b" };
        List<int> derived = new Derived { 3, -2 };
        foreach (var skip in new[] { -1, 0, 1, 2, 3, int.MaxValue })
        {
            Row(() => array.Skip(skip).Append(7).ToArray());
            Row(() => array.Skip(skip).Prepend(7).ToArray());
            Row(() => array.Skip(skip).Append(7).Prepend(8).Append(9).ToArray());
            Row(() => array.Skip(skip).Concat(array).ToArray());
            Row(() => array.Skip(skip).Concat(list).ToArray());
            Row(() => array.Skip(skip).Take(1).Append(7).ToArray());
            Row(() => array.Take(5).Skip(skip).Prepend(7).ToArray());
            Row(() => array.Skip(1).Skip(skip).Append(7).ToArray());
            Row(() => array.Skip(skip).Concat(array).Concat(list).ToArray());
            Row(() => array.Skip(skip).Append(7).Concat(array).ToArray());
            Row(() => array.Skip(skip).Concat(array).Append(7).ToArray());
            Row(() => array.Skip(skip).Append(7).Concat(none).ToArray());
            Row(() => array.Skip(skip).Concat(none).Append(7).ToArray());
            Row(() => array.Skip(skip).Concat(list).Concat(none).ToArray());
            Row(() => list.Skip(skip).Concat(none).Concat(array).ToArray());
            Row(() => array.Skip(skip).Select(x => x + 1).Append(7).ToArray());
            Row(() => array.Skip(skip).Append(7).Select(x => x + 1).ToArray());
            Row(() => array.Skip(skip).Append(7).Where(x => x > 0).ToArray());
            Row(() => array.Skip(skip).Append(7).ToList().ToArray());
            Row(() => list.Skip(skip).Append(7).ToArray());
            Row(() => list.Skip(skip).Prepend(7).ToArray());
            Row(() => list.Skip(skip).Prepend(7).Prepend(8).ToArray());
            Row(() => list.Skip(skip).Concat(list).ToArray());
            Row(() => list.Skip(skip).Concat(array).ToArray());
            Row(() => list.Skip(skip).Take(1).Append(7).ToArray());
            Row(() => list.Take(5).Skip(skip).Append(7).ToArray());
            Row(() => list.Skip(skip).Concat(list).Concat(array).ToArray());
            Row(() => list.Skip(skip).Select(x => x + 1).Prepend(7).ToArray());
            Row(() => list.Skip(skip).Append(7).ToList().ToArray());
            Row(() => covariant.Skip(skip).Append("c").ToArray());
            Row(() => covariant.Skip(skip).Concat(covariant).ToArray());
            Row(() => derived.Skip(skip).Append(7).ToArray());
            Row(() => derived.Skip(skip).Concat(list).ToArray());
        }

        static void Row<T>(Func<T[]> go)
        {
            try { Console.WriteLine(string.Join(",", go())); }
            catch (ArgumentException e) { Console.WriteLine(e.GetType().Name + " " + (e.ParamName ?? "none")); }
        }

        sealed class Derived : List<int>
        {
        }
        """;

    private const string Shrunk = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        foreach (var kept in new[] { 0, 1, 599, 600 })
        {
            var noise = new long[600];
            Array.Fill(noise, -7L);
            noise = null;
            GC.Collect();
            Show(kept, (a, b, go) => a.Where(x => go(x)).Concat(b).ToArray());
            Show(kept, (a, b, go) => new List<long>(a).Where(x => go(x)).Concat(b).ToArray());
            Show(kept, (a, b, go) => a.Select(x => go(x) ? x : 0L).Concat(b).ToArray());
        }

        static void Show(int kept, Func<long[], List<long>, Func<long, bool>, long[]> run)
        {
            var b = new List<long>();
            for (var i = 1; i <= 600; i++) b.Add(i);
            bool Go(long x)
            {
                if (b.Count > kept) b.RemoveRange(kept, b.Count - kept);
                return true;
            }

            var made = run(new long[] { -1, -2 }, b, Go);
            var (sum, zeros) = (0L, 0);
            foreach (var item in made)
            {
                sum += item;
                zeros += item == 0 ? 1 : 0;
            }

            Console.WriteLine(kept + " " + made.Length + " " + sum + " " + zeros);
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

    [Fact]
    public void ASkipPastTheEndUnderAnItemOrOneOperandFailsOrAnswersAsTheRunningLibraryDoes()
    {
        Parity.Intercepted(PastTheEnd);

        var entries = ReportReader.Chains(Harness.Report(PastTheEnd).Report);
        string[] copied = ["Skip.Append.ToArray", "Skip.Prepend.ToArray", "Skip.Concat.ToArray"];
        Assert.All(copied, chain => Assert.Contains(entries, entry => entry.Chain == chain));
        var taken = entries.Where(entry => copied.Contains(entry.Chain));
        Assert.All(taken, entry => Assert.Equal(string.Empty, entry.Reason));
    }

    [Theory]
    [InlineData("KA", 10, true)]
    [InlineData("KP", 10, true)]
    [InlineData("KPA", 10, true)]
    [InlineData("TKA", 10, true)]
    [InlineData("KC", 10, true)]
    [InlineData("KL", 10, true)]
    [InlineData("KA", 11, false)]
    [InlineData("KPA", 11, false)]
    [InlineData("KC", 11, false)]
    [InlineData("A", 10, false)]
    [InlineData("C", 10, false)]
    [InlineData("KSA", 10, false)]
    [InlineData("KAC", 10, false)]
    [InlineData("KCA", 10, false)]
    [InlineData("KLC", 10, false)]
    [InlineData("WKA", 10, false)]
    public void OnlyACopyOfABareWindowUnderSystemLinqTenIsMadeUnguarded(string links, int major, bool unguarded)
    {
        foreach (var root in new[] { RootKind.Array, RootKind.List })
        {
            var copies = Unguarded(links, major, root, TestContext.Current.CancellationToken);

            Assert.Equal(unguarded, copies.Any(copy => !BehindAnEmptyOperand(copy)));
        }
    }

    // With its operand empty such a chain is the window under what is left, and System.Linq 10 copies that one
    // unguarded too: the copy is made the same way, and only on the path where the operand has no elements.
    [Theory]
    [InlineData("KAC", 10, true)]
    [InlineData("KCA", 10, true)]
    [InlineData("KLC", 10, true)]
    [InlineData("KAC", 11, false)]
    [InlineData("KCA", 11, false)]
    [InlineData("KLC", 11, false)]
    public void ACopyOfAWindowBehindAnEmptyOperandIsMadeAsTheWindowUnderTheRestIs(string links, int major, bool made)
    {
        foreach (var root in new[] { RootKind.Array, RootKind.List })
        {
            var copies = Unguarded(links, major, root, TestContext.Current.CancellationToken);

            Assert.Equal(made, copies.Length > 0);
            Assert.All(copies, copy => Assert.True(BehindAnEmptyOperand(copy)));
        }
    }

    private static VariableDeclaratorSyntax[] Unguarded(string links, int major, RootKind root, CancellationToken stop)
    {
        var built = EmitterPlans.Build(links, TerminalKind.ToArray);
        var plan = built with { Root = root, Terminal = built.Terminal with { LinqMajor = major } };

        return [.. CSharpSyntaxTree.ParseText(Emitter.Emit(plan).Render(), cancellationToken: stop)
            .GetRoot(stop).DescendantNodes()
            .OfType<VariableDeclaratorSyntax>()
            .Where(variable => variable.Identifier.ValueText == "slice")
            .Where(slice => !Tests(slice).Any(test => test.Condition.ToString() == "count != 0"))];
    }

    private static bool BehindAnEmptyOperand(VariableDeclaratorSyntax copy) => Tests(copy).Any(test =>
        test.Condition.ToString() is var asked && asked.StartsWith("concat", StringComparison.Ordinal)
        && (asked.EndsWith(".Length == 0", StringComparison.Ordinal)
            || asked.EndsWith(".Count == 0", StringComparison.Ordinal))
        && test.Statement.Span.Contains(copy.Span));

    private static IEnumerable<IfStatementSyntax> Tests(VariableDeclaratorSyntax copy) =>
        copy.Ancestors().OfType<IfStatementSyntax>();

    [Theory]
    [InlineData(Changed)]
    [InlineData(Results)]
    [InlineData(Shrunk)]
    public void AChangedListTheResultAndAnOverflowAreThoseOfSystemLinq(string program) => Parity.Intercepted(program);
}
