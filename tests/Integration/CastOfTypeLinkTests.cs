using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

// Cast and OfType behind a link: every answer, exception and lambda call is compared with System.Linq's.
public sealed class CastOfTypeLinkTests
{
    private const string Helpers = """

        class Base { public override string ToString() => GetType().Name; }

        class Derived : Base { }

        static class T
        {
            public static void Write<R>(Func<R> go)
            {
                try { Console.WriteLine(go() is { } answer ? answer.ToString() : "null"); }
                catch (ArgumentNullException e) { Console.WriteLine(e.GetType().Name + " " + e.ParamName); }
                catch (Exception e) { Console.WriteLine(e.GetType().Name); }
            }

            public static bool Seen(object? item)
            {
                Console.WriteLine("where " + item);
                return true;
            }

            public static R Made<R>(R item)
            {
                Console.WriteLine("select " + item);
                return item;
            }
        }
        """;

    [Fact]
    public void ACastBehindALinkConvertsEachElementAsSystemLinqDoes()
    {
        Compare("""
            using System;
            using System.Collections.Generic;
            using System.Linq;

            object[] good = ["a", "bb", null!, "ccc"];
            object[] first = [1, "bb", "ccc"];
            object[] middle = ["a", 2, "ccc"];
            object[] last = ["a", "bb", 3];
            object[] none = [];

            foreach (var a in new[] { good, first, middle, last, none })
            {
                var l = new List<object>(a);
                T.Write(() => a.Where(T.Seen).Cast<string>().Count());
                T.Write(() => a.Where(T.Seen).Cast<string>().First());
                T.Write(() => a.Where(T.Seen).Cast<string>().Last());
                T.Write(() => a.Where(T.Seen).Cast<string>().ElementAt(1));
                T.Write(() => a.Where(T.Seen).Cast<string>().Any());
                T.Write(() => a.Where(T.Seen).Cast<string>().Contains("bb"));
                T.Write(() => string.Join(",", a.Where(T.Seen).Cast<string>().ToArray()));
                T.Write(() => a.Where(T.Seen).Cast<string>().ToList().Capacity);
                T.Write(() => a.Select(T.Made).Cast<string>().Count());
                T.Write(() => l.Select(T.Made).Cast<string>().Count());
                T.Write(() => l.Where(T.Seen).Cast<string>().Where(T.Seen).Select(T.Made).Last());
                T.Write(() => l.Select(T.Made).Cast<string>().Select(T.Made).ElementAt(1));
                T.Write(() => a.Select(T.Made).Cast<string>().Skip(1).Take(2).Count());
            }
            """);
    }

    [Fact]
    public void ACovariantCastAndAValueCastAnswerAsSystemLinq()
    {
        Compare("""
            using System;
            using System.Linq;

            Derived[] deep = [new Derived(), new Derived()];
            int[] ints = [1, 2, 3];
            int[] empty = [];
            DayOfWeek[] days = [DayOfWeek.Monday, DayOfWeek.Friday];

            T.Write(() => deep.Where(T.Seen).Cast<Base>().Where(T.Seen).Count());
            T.Write(() => deep.Where(T.Seen).Cast<Base>().Select(T.Made).First());
            T.Write(() => deep.Where(T.Seen).Cast<Base>().Take(2).Last());
            T.Write(() => deep.Select(T.Made).Cast<object>().Select(T.Made).Last());
            T.Write(() => deep.Select(T.Made).Cast<object>().ToArray().GetType().Name);

            foreach (var a in new[] { ints, empty })
            {
                T.Write(() => a.Where(x => x > 0).Cast<object>().Count());
                T.Write(() => string.Join(",", a.Select(T.Made).Cast<object>().ToList()));
                T.Write(() => a.Where(x => x > 0).Cast<int?>().Sum());
                T.Write(() => a.Where(x => x > 0).Cast<long>().Count());
                T.Write(() => a.Where(x => x > 0).Cast<uint>().First());
                T.Write(() => a.Select(T.Made).Cast<string>().Any());
                T.Write(() => a.Where(x => x > 0).Cast<IComparable>().Select(T.Made).Last());
            }

            T.Write(() => days.Where(x => x > 0).Cast<int>().Sum());
            """);
    }

    [Fact]
    public void OfTypeOverReferencesBehindALinkTakesTheElementsSystemLinqTakes()
    {
        Compare("""
            using System;
            using System.Collections.Generic;
            using System.Linq;

            object[] mixed = ["a", 1, null!, "bb", 2.5, "ccc", 4];
            object[] none = [];
            string?[] holes = ["d", null, "ee"];

            foreach (var a in new[] { mixed, none })
            {
                var l = new List<object>(a);
                T.Write(() => a.Where(T.Seen).OfType<string>().Count());
                T.Write(() => a.Where(T.Seen).OfType<string>().Any());
                T.Write(() => a.Where(T.Seen).OfType<string>().First());
                T.Write(() => a.Where(T.Seen).OfType<string>().Last());
                T.Write(() => a.Where(T.Seen).OfType<string>().ElementAt(1));
                T.Write(() => a.Where(T.Seen).OfType<string>().Contains("bb"));
                T.Write(() => string.Join(",", a.Where(T.Seen).OfType<string>().ToArray()));
                T.Write(() => a.Where(T.Seen).OfType<string>().ToList().Capacity);
                T.Write(() => a.Select(T.Made).OfType<string>().Select(T.Made).Last());
                T.Write(() => l.Select(T.Made).OfType<string>().Select(T.Made).ElementAt(1));
                T.Write(() => l.Where(T.Seen).OfType<string>().Select(T.Made).Count());
                T.Write(() => l.Where(T.Seen).OfType<string>().Where(T.Seen).Select(T.Made).Last());
                T.Write(() => l.Select(T.Made).OfType<string>().Skip(1).First());
                T.Write(() => l.Select(T.Made).OfType<IComparable>().Take(2).Count());
            }

            T.Write(() => holes.Where(T.Seen).OfType<string>().Count());
            T.Write(() => holes.Select(T.Made).OfType<object>().Count());
            """);
    }

    [Fact]
    public void OfTypeBehindASkipOfAListCountsWhatSystemLinqCounts()
    {
        Compare("""
            using System;
            using System.Collections.Generic;
            using System.Linq;

            object[] mixed = ["a", 1, null!, "bb", 2.5, "ccc"];
            object[] one = ["a"];
            object[] none = [];

            foreach (var a in new[] { mixed, one, none })
            {
                var list = new List<object>(a);
                T.Write(() => list.Skip(1).OfType<string>().Count());
            }
            """);
    }

    [Theory]
    [InlineData("Cast<string>()")]
    [InlineData("OfType<string>()")]
    public void AForeachOverAConvertingLinkIsReportedWithNoTerminal(string call)
    {
        var source = "using System;\nusing System.Linq;\nobject[] a = [\"a\"];\n"
            + "foreach (var v in a.Where(x => x != null)." + call + ") Console.WriteLine(v);\n";

        var entry = Assert.Single(ReportReader.Chains(Harness.Report(source).Report));

        Assert.Equal(("NoTerminal", string.Empty), (entry.Reason, entry.Link));
    }

    [Theory]
    [InlineData("new int[] { 1 }.Where(x => x > 0).Cast<int>().Count()")]
    [InlineData("new int[] { 1 }.Where(x => x > 0).OfType<int>().Count()")]
    [InlineData("new object[] { 1 }.Where(x => x != null).OfType<int>().Count()")]
    [InlineData("new int[] { 1 }.Where(x => x > 0).OfType<object>().Count()")]
    [InlineData("new object[] { 1 }.Cast<string>().Where(x => x != null).Count()")]
    [InlineData("new object[] { \"a\" }.Skip(0).Cast<string>().Count()")]
    [InlineData("new object[] { \"a\" }.Where(x => x != null).Cast<string>().SequenceEqual(new[] { \"a\" })")]
    [InlineData("new object[] { \"a\" }.Where(x => x != null).Cast<string>().Concat(new[] { \"b\" }).Count()")]
    public void TheFormsBehindALinkThatAreNotReadStayOnSystemLinq(string call)
    {
        Parity.Untouched("using System;\nusing System.Linq;\nConsole.WriteLine(" + call + ");\n");
    }

    private static void Compare(string program)
    {
        var source = program + Helpers;

        var result = Parity.Intercepted(source);

        Assert.Null(result.Failure);
        var chains = ReportReader.Chains(Harness.Report(source).Report);
        Assert.All(
            chains,
            chain => Assert.Equal((ReportDescriptors.InterceptedId, chain.Chain), (chain.Id, chain.Chain)));
    }
}
