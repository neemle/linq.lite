using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class AggregateRefusalTests
{
    private const string Header = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n";

    private const string Generic = """
        var list = new List<int> { 1, 2, 3 };
        Console.WriteLine(G.Run(new[] { 1, 2, 3 }, list, 7));

        static class G
        {
            public static string Run<T>(T[] a, List<T> l, T seed) => STATEMENT + "";
        }
        """;

    private const string Nested = """

        class Outer<T>
        {
            public class Inner
            {
            }

            public enum Kind
            {
                First,
            }
        }
        """;

    private const string Keyword = """

        class @event
        {
        }
        """;

    private const string Hidden = """

        static class Holder
        {
            private class Secret
            {
            }

            public static object Run(int[] a) => a.Where(x => x > 0).Aggregate(new Secret(), (t, x) => t);
        }
        """;

    [Theory]
    [InlineData("a.Select(x => x).Skip(1).Aggregate(seed, (t, x) => x)")]
    [InlineData("a.Select(x => x).Skip(1).Aggregate(new { N = 0 }, (t, x) => new { N = t.N + 1 }).N")]
    [InlineData("a.Skip(1).Select(x => x).Aggregate(0, (n, x) => n + 1, n => default(T))")]
    [InlineData("l.Select(x => x).Take(2).Aggregate(new List<T>(), (all, x) => { all.Add(x); return all; }).Count")]
    public void ASeededFormOverAnAccumulatorOfATypeParameterBehindASelectAndAWindowStaysOnSystemLinq(
        string statement)
    {
        var source = Header + Generic.Replace("STATEMENT", statement, StringComparison.Ordinal);

        var chain = Assert.Single(ReportReader.Chains(Harness.Report(source).Report));

        Assert.Equal(ReportDescriptors.RefusedId, chain.Id);
        Assert.Equal("TerminalNotEmitted", chain.Reason);
        Assert.Equal("Aggregate", chain.Link);
        Parity.Untouched(source);
    }

    [Theory]
    [InlineData("a.Where(x => true).Aggregate(seed, (t, x) => x)")]
    [InlineData("a.Select(x => x).Aggregate(seed, (t, x) => x)")]
    [InlineData("a.Select(x => x).Aggregate(0, (n, x) => n + 1, n => new List<T>().Count + n + \"\" + default(T))"
        + ".Length")]
    [InlineData("a.Select(x => x).Aggregate(0, (n, x) => n + 1, n => default(T))")]
    [InlineData("l.Where(x => true).Select(x => x).Aggregate(new List<T>(), (all, x) => { all.Add(x); return all; })"
        + ".Count")]
    [InlineData("l.Select(x => x).Where(x => true).Aggregate((seed, 0), (t, x) => (x, t.Item2 + 1)).Item2")]
    [InlineData("a.Select(x => x).Aggregate((t, x) => x)")]
    [InlineData("a.Select(x => x).Aggregate(new { N = 0 }, (t, x) => new { N = t.N + 1 }).N")]
    [InlineData("l.Where(x => true).Select(x => x).Aggregate(0, (n, x) => n + 1, n => new { n }).n")]
    [InlineData("l.Select(x => x).Aggregate(new { N = 0 }, (t, x) => new { N = t.N + 1 }, t => new { t }).t.N")]
    [InlineData("a.Select(x => x).Aggregate(\"\", (t, x) => t + x)")]
    [InlineData("l.Where(x => true).Aggregate(new List<T>(), (all, x) => { all.Add(x); return all; }).Count")]
    public void EveryOtherFormAtAGenericSiteIsInterceptedAndAnswersAsSystemLinq(string statement)
    {
        var source = Header + Generic.Replace("STATEMENT", statement, StringComparison.Ordinal);

        var chain = Assert.Single(ReportReader.Chains(Harness.Report(source).Report));

        Assert.Equal(ReportDescriptors.InterceptedId, chain.Id);
        Parity.Intercepted(source);
    }

    [Theory]
    [InlineData("a.Aggregate((t, x) => t + x)", "LinkOutsideUnitTable")]
    [InlineData("a.Select(x => \"s\" + x).Aggregate<object>((t, x) => x)", "LinkOutsideUnitTable")]
    public void AFormOrTypeTheGeneratorCannotWriteStaysOnSystemLinqAndSaysWhy(string expression, string reason)
    {
        var source = Header + "var a = new[] { 1, 2, 3 };\nConsole.WriteLine(" + expression + ");\n";

        var run = Harness.Report(source);
        var chain = Assert.Single(ReportReader.Chains(run.Report));

        Assert.Equal(ReportDescriptors.RefusedId, chain.Id);
        Assert.Equal(reason, chain.Reason);
        Parity.Untouched(source);
    }

    [Theory]
    [InlineData("a.Where(x => x > 0).Aggregate(new { Sum = 0 }, (t, x) => new { Sum = t.Sum + x }).Sum")]
    [InlineData("a.Where(x => x > 0).Aggregate(0, (t, x) => t + x, t => new { t }).t")]
    [InlineData("a.Skip(1).Aggregate(new { Sum = 0 }, (t, x) => new { Sum = t.Sum + x }, t => new { t }).t.Sum")]
    [InlineData("a.Where(x => x > 0).Aggregate<int, dynamic>(0, (t, x) => t)")]
    public void AnAccumulatorOrResultTheFileCannotWriteIsInterceptedAndAnswersAsSystemLinq(string expression)
    {
        var source = Header + "var a = new[] { 1, 2, 3 };\nConsole.WriteLine(" + expression + ");\n";

        var chain = Assert.Single(ReportReader.Chains(Harness.Report(source).Report));

        Assert.Equal(ReportDescriptors.InterceptedId, chain.Id);
        Parity.Intercepted(source);
    }

    [Theory]
    [InlineData("a.Where(x => x > 0).Aggregate(new Outer<int>.Inner(), (t, x) => t)", "TypeTextNotSupported", Nested)]
    [InlineData("a.Where(x => x > 0).Aggregate(new List<Outer<int>.Inner>(), (t, x) => t)", "TypeTextNotSupported",
        Nested)]
    [InlineData("a.Where(x => x > 0).Aggregate(Outer<int>.Kind.First, (t, x) => t)", "TypeTextNotSupported", Nested)]
    [InlineData("a.Where(x => x > 0).Aggregate(new @event(), (t, x) => t)", "TypeTextNotSupported", Keyword)]
    [InlineData("a.Where(x => x > 0).Aggregate((@class: 0, Other: 1), (t, x) => t)", "TypeTextNotSupported", "")]
    [InlineData("a.Select(x => \"s\").Aggregate(\"\", (Func<string, object, string>)((t, x) => t))",
        "LinkOutsideUnitTable", "")]
    public void AnAccumulatorOrSourceTypeThatCannotBeWrittenIsReportedWithItsReason(
        string expression,
        string reason,
        string declarations)
    {
        var source = Header + "var a = new[] { 1, 2, 3 };\nConsole.WriteLine(" + expression + ");\n" + declarations;

        var chain = Assert.Single(ReportReader.Chains(Harness.Report(source).Report));

        Assert.Equal(ReportDescriptors.RefusedId, chain.Id);
        Assert.Equal(reason, chain.Reason);
        Parity.Untouched(source);
    }

    [Fact]
    public void AnAccumulatorOfAPrivateTypeIsInterceptedAndAnswersAsSystemLinq()
    {
        var source = Header + "Console.WriteLine(Holder.Run(new[] { 1, 2, 3 }));\n" + Hidden;

        Assert.Equal(2, Parity.InterceptorCount(Parity.Intercepted(source)));
    }

    [Fact]
    public void AnObsoleteAccumulatorAtAGenericSiteIsNotWrittenAndIsIntercepted()
    {
        var source = Header + """
            #pragma warning disable CS0618
            Console.WriteLine(G.Run(new[] { 1, 2, 3 }));
            #pragma warning restore CS0618

            [Obsolete("old")]
            class Old
            {
            }

            static class G
            {
            #pragma warning disable CS0618
                public static object Run<T>(T[] a) => a.Select(x => x).Aggregate(new Old(), (old, x) => old);
            #pragma warning restore CS0618
            }
            """;

        var chain = Assert.Single(ReportReader.Chains(Harness.Report(source).Report));

        Assert.Equal(ReportDescriptors.InterceptedId, chain.Id);
        Assert.Equal(2, Parity.InterceptorCount(Parity.Intercepted(source)));
    }

    [Fact]
    public void TheStaticCallFormStaysOnSystemLinq()
    {
        var source = Header + """
            var a = new[] { 1, 2, 3 };
            Console.WriteLine(Enumerable.Aggregate(a.Where(x => x > 0), (t, x) => t + x));
            """;

        var run = Harness.Report(source);

        Assert.All(ReportReader.Chains(run.Report), chain => Assert.Equal(ReportDescriptors.RefusedId, chain.Id));
        Parity.Untouched(source);
    }

    [Fact]
    public void AUserExtensionNamedAggregateStaysTheUsersOwn()
    {
        var source = Header + """
            var a = new[] { 1, 2, 3 };
            Console.WriteLine(a.Where(x => x > 0).Aggregate((t, x) => t + x));

            static class Mine
            {
                public static int Aggregate(this IEnumerable<int> source, Func<int, int, int> func) => 42;
            }
            """;

        var run = Harness.Report(source);

        Assert.All(ReportReader.Chains(run.Report), chain => Assert.Equal(ReportDescriptors.RefusedId, chain.Id));
        Parity.Untouched(source);
    }
}
