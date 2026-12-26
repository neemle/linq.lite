using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class NestedGenericTypeTests
{
    private const string Header = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n";

    private const string Types = """

        class Outer<T>
        {
            public class Inner
            {
                public int V { get; init; }

                public override string ToString() => typeof(T).Name + V;
            }

            public class Pair<TOther>
            {
                public struct Deep
                {
                    public int V { get; set; }
                }
            }

            public enum Kind
            {
                First,
                Second,
            }
        }

        class @event
        {
            public override string ToString() => "event";
        }

        class cafe\u0301
        {
            public override string ToString() => "accent";
        }

        class tie\u203Fname
        {
            public override string ToString() => "tie";
        }

        class \u2167
        {
            public override string ToString() => "eight";
        }
        """;

    public static TheoryData<string, string, string> Elements => new()
    {
        { "Outer<string>.Inner", "new() { V = 1 }", "new() { V = 2 }" },
        { "Outer<int>.Kind", "Outer<int>.Kind.First", "Outer<int>.Kind.Second" },
        { "Outer<int>.Kind?", "Outer<int>.Kind.First", "null" },
        { "Outer<(int a, string b)>.Pair<long>.Deep", "default", "new() { V = 2 }" },
        { "Outer<Outer<int>.Kind[]>.Inner?", "null", "new() { V = 3 }" },
        { "List<int>.Enumerator", "new List<int> { 1 }.GetEnumerator()", "default" },
        { "Dictionary<string, int>.KeyCollection", "new Dictionary<string, int> { [\"k\"] = 1 }.Keys",
            "new Dictionary<string, int>().Keys" },
        { "@event", "new()", "new()" },
        { "(int @class, @event Other)", "(1, new())", "(2, new())" },
        { "cafe\\u0301", "new()", "new()" },
        { "tie\\u203Fname", "new()", "new()" },
        { "\\u2167", "new()", "new()" },
    };

    [Theory]
    [MemberData(nameof(Elements))]
    public void AnElementOfTheTypeIsCarriedByEveryTerminal(string element, string first, string second) =>
        ContinuedTerminalRun.Intercepted(
            ElementShapePrograms.Source(element, first, second, Types), ElementShapePrograms.Chains);

    [Theory]
    [InlineData("a.Select(x => new Outer<int>.Inner { V = x }).ToList()[1]")]
    [InlineData("a.Select(x => new Outer<int>.Inner { V = x }).Where(x => x.V > 1).Count()")]
    [InlineData("a.Select(x => (Outer<int>.Kind)(x % 2)).ToArray().Length")]
    [InlineData("a.Select(x => (@class: x, Other: 1)).Last()")]
    [InlineData("a.Where(x => x > 0).Aggregate(new Outer<int>.Inner(), (t, x) => t)")]
    [InlineData("a.Where(x => x > 0).Aggregate(new List<Outer<int>.Inner>(), (t, x) => t)")]
    [InlineData("a.Where(x => x > 0).Aggregate(Outer<int>.Kind.First, (t, x) => t)")]
    [InlineData("a.Where(x => x > 0).Aggregate(0, (t, x) => t + x, t => new Outer<string>.Inner { V = t })")]
    [InlineData("a.Where(x => x > 0).Aggregate(new @event(), (t, x) => t)")]
    [InlineData("a.Where(x => x > 0).Aggregate((@class: 0, Other: 1), (t, x) => t)")]
    public void AResultOrAnAccumulatorOfTheTypeIsIntercepted(string expression)
    {
        var source = Header + "var a = new[] { 1, 2, 3 };\nConsole.WriteLine(" + expression + ");\n" + Types;

        var chain = Assert.Single(ReportReader.Chains(Harness.Report(source).Report));

        Assert.Equal(ReportDescriptors.InterceptedId, chain.Id);
        Parity.Intercepted(source);
    }

    [Fact]
    public void AGenericSiteWhoseTypeParameterStandsInTheOuterTypeOnlyIsIntercepted()
    {
        var source = Header + """
            Run.Chains(new[] { new Outer<string>.Inner { V = 1 }, new Outer<string>.Inner { V = 2 } }, "s");
            Run.Chains(new[] { new Outer<int>.Inner { V = 3 } }, 5);

            static class Run
            {
                public static void Chains<T>(Outer<T>.Inner[] a, T seed)
                {
                    var l = new List<Outer<T>.Pair<int>.Deep> { default, new() { V = 7 } };
                    Console.WriteLine(a.Where(x => x.V > 0).ToArray().Length);
                    Console.WriteLine(a.Where(x => x.V > 1).FirstOrDefault());
                    Console.WriteLine(l.Select(x => x.V).Sum());
                    Console.WriteLine(l.Select(x => new Outer<T>.Inner { V = x.V }).Last());
                    Console.WriteLine(seed);
                }
            }

            """ + Types;

        ContinuedTerminalRun.Intercepted(
            source, "Where.ToArray", "Where.FirstOrDefault", "Select.Sum", "Select.Last");
    }
}
