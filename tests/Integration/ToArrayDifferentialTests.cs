using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ToArrayDifferentialTests
{
    public static TheoryData<string, int> Cases
    {
        get
        {
            var data = new TheoryData<string, int>();
            foreach (var root in ToArrayPrograms.Roots)
            {
                foreach (var length in ToArrayPrograms.Lengths)
                {
                    data.Add(root, length);
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void EveryChainOfWhereAndSelectGivesWhatSystemLinqGivesAndALinkPerCall(string root, int length)
    {
        var expressions = ToArrayPrograms.Chains.Select(chain => ToArrayPrograms.Expression(chain, "a"));

        var result = Parity.Intercepted(ToArrayPrograms.Source(root, length, expressions));

        Assert.Null(result.Failure);
        Assert.Equal(
            2 * ToArrayPrograms.Chains.Sum(chain => chain.Length + 1),
            Parity.InterceptorCount(result));
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void TheResultIsANewArrayOfTheLastElementTypeThatNeverIsTheSource(string root, int length)
    {
        var expressions = ToArrayPrograms.Chains.Select(chain => ToArrayPrograms.Expression(chain, "a"));

        var result = Parity.Intercepted(ToArrayPrograms.Source(root, length, expressions));

        var lines = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        var typed = lines.Count(line => line.StartsWith("System.Int32[] ", StringComparison.Ordinal));
        Assert.Equal(ToArrayPrograms.Chains.Length, typed);
        Assert.All(
            lines.Where(line => line.StartsWith("alias", StringComparison.Ordinal)),
            line => Assert.Equal("alias False", line));
        Assert.All(
            lines.Where(line => line.StartsWith("independent", StringComparison.Ordinal)),
            line => Assert.Equal("independent True", line));
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void ElementsOfOtherTypesCarryTheirTypeNullabilityAndTupleNamesThroughTheResult(string root, int length)
    {
        var result = Parity.Intercepted(ToArrayPrograms.Source(root, length, ToArrayPrograms.Typed));

        Assert.Null(result.Failure);
        Assert.Contains("System.String[] ", result.Output, StringComparison.Ordinal);
        Assert.Contains("Box[] ", result.Output, StringComparison.Ordinal);
        Assert.Contains("System.Nullable`1[System.Int32][] ", result.Output, StringComparison.Ordinal);
        Assert.Contains("System.Int32[][] ", result.Output, StringComparison.Ordinal);
        Assert.Contains("System.Object[] ", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void ARootThatIsAnArrayOfADerivedTypeStillGivesAnArrayOfExactlyTheLastElementType()
    {
        const string statements = """
            object[] a = new string[] { "x", "y", "z" };
            var kept = a.Where(x => x != null).ToArray();
            var mapped = a.Select(x => x).ToArray();
            Console.WriteLine(kept.GetType() + " " + string.Join(",", kept));
            Console.WriteLine(mapped.GetType() + " " + string.Join(",", mapped));
            Console.WriteLine(ReferenceEquals(kept, a) + " " + ReferenceEquals(mapped, a));
            mapped[0] = new object();
            Console.WriteLine(mapped[0].GetType());
            """;

        var result = Parity.Intercepted("using System;\nusing System.Linq;\n\n" + statements);

        Assert.Null(result.Failure);
        Assert.StartsWith("System.Object[] x,y,z", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void AnEmptyResultIsAnEmptyArrayOfTheRightTypeWhichEveryCallMayShare()
    {
        const string statements = """
            int[] a = { 1, 2, 3 };
            var none = a.Where(x => x > 10).ToArray();
            var noneSelected = a.Where(x => x > 10).Select(x => "s").ToArray();
            Console.WriteLine(
                none.GetType() + " " + none.Length + " " + noneSelected.GetType() + " " + noneSelected.Length);
            """;

        var result = Parity.Intercepted("using System;\nusing System.Linq;\n\n" + statements);

        Assert.Equal("System.Int32[] 0 System.String[] 0", result.Output.Trim());
    }

    [Fact]
    public void ToArrayDirectlyOnAnArrayOrAListRootIsNotInterceptedAndListToArrayIsNotALinqCall()
    {
        const string statements = """
            int[] a = { 1, 2, 3 };
            var l = new List<int> { 1, 2, 3 };
            var span = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(l);
            Console.WriteLine(a.ToArray().Length + " " + l.ToArray().Length + " " + span.ToArray().Length);
            """;

        var usings = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n";
        var result = Parity.Untouched(usings + statements);

        Assert.Equal("3 3 3", result.Output.Trim());
    }

    [Fact]
    public void ToArrayInTheMiddleOfAChainSplitsItIntoTwoInterceptedChains()
    {
        const string statements = """
            int[] a = { 1, 2, 3, 4, 5 };
            Console.WriteLine(a.Where(x => x > 1).ToArray().Select(x => x * 2).Count());
            """;

        var result = Parity.Intercepted("using System;\nusing System.Linq;\n\n" + statements);

        Assert.Equal("4", result.Output.Trim());
        Assert.Equal(4, Parity.InterceptorCount(result));
    }
}
