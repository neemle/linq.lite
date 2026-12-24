using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class RepeatRootTests
{
    [Theory]
    [InlineData("Enumerable.Repeat(3, 4).Select(x => T.F(x)).Sum()")]
    [InlineData("Enumerable.Repeat<int>(3, 4).Where(x => T.P(x)).Count()")]
    [InlineData("System.Linq.Enumerable.Repeat(\"a\", 4).Select(x => x.Length).Sum()")]
    [InlineData("(Enumerable.Repeat(3, 4)).Sum()")]
    [InlineData("Enumerable.Repeat(count: 4, element: 3).Count()")]
    [InlineData("Repeat(3, 4).Where(x => T.P(x)).Select(x => T.F(x)).Sum()")]
    [InlineData("Enumerable.Repeat((int?)null, 2).Where(x => x is null).Count()")]
    public void EveryWayToWriteTheCallIsOneRootAndTheChainIsIntercepted(string expression)
    {
        var source = RootPrograms.Printing(expression);
        var run = Harness.Report(source);

        Parity.AssertIntercepted(Harness.Classic(source), run.Result);
        var chain = Assert.Single(ReportReader.Chains(run.Report));
        Assert.Equal(ReportDescriptors.InterceptedId, chain.Id);
        Assert.Equal(chain.Chain.Split('.').Length + 1, Parity.InterceptorCount(run.Result));
    }

    [Fact]
    public void AMethodNamedRepeatOfAnotherTypeIsNoRoot()
    {
        var run = Harness.Report(RootPrograms.Printing("Mine.Repeat(1, 4).Select(x => T.F(x)).Sum()"));

        Assert.Empty(run.Result.GeneratedSources);
        Assert.Equal("RootTypeNotSupported", Assert.Single(ReportReader.Chains(run.Report)).Reason);
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("int.MinValue")]
    public void ABadCountFailsAtTheRootCallAfterTheElementAndBeforeAnyLaterArgument(string count)
    {
        var call = "Enumerable.Repeat(T.Seen(\"element\", 3), " + count + ")";
        var run = Parity.Intercepted(RootPrograms.Running(
            call + ".Select(T.Seen<Func<int, int>>(\"selector\", x => T.F(x))).Sum()",
            call + ".Count()"));

        Assert.DoesNotContain("seen selector", run.Output, StringComparison.Ordinal);
        Assert.Equal(2, run.Output.Split("seen element").Length - 1);
        Assert.Equal(2, run.Output.Split("System.ArgumentOutOfRangeException count").Length - 1);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("1")]
    [InlineData("4")]
    public void EveryStateGivesTheElementsLambdaCallsAndCapacityOfSystemLinq(string count)
    {
        var number = "Enumerable.Repeat(3, " + count + ")";
        var text = "Enumerable.Repeat(\"ab\", " + count + ")";
        var none = "Enumerable.Repeat<string?>(null, " + count + ")";

        Parity.Intercepted(RootPrograms.Running(
            number + ".Count()",
            number + ".Sum()",
            "T.List(" + number + ".ToList())",
            number + ".Select(x => T.F(x)).Count()",
            number + ".Select(x => T.F(x)).Select(x => x - 1).Sum()",
            "T.List(" + number + ".Select(x => T.F(x)).ToList())",
            number + ".Where(x => T.P(x)).Select(x => T.F(x)).Sum()",
            "T.List(" + number + ".Select(x => T.F(x)).Where(x => T.P(x)).Select(x => x + 1).Where(x => x > 1)"
                + ".ToList())",
            "T.List(" + text + ".ToList())",
            "T.List(" + text + ".Select(x => x + \"!\").Where(x => x.Length > 1).ToList())",
            "T.List(" + none + ".ToList())",
            none + ".Where(x => x is null).Count()"));
    }

    [Fact]
    public void TheSumOfARepeatOverflowsWhereSystemLinqOverflows()
    {
        var run = Parity.Intercepted(RootPrograms.Running("Enumerable.Repeat(int.MaxValue, 2).Sum()"));

        Assert.Contains("System.OverflowException", run.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void TheElementIsMadeOnceAndEveryLambdaGetsThatInstance()
    {
        Parity.Intercepted(RootPrograms.Of("""
            var kept = new object();
            Console.WriteLine(Enumerable.Repeat(T.Seen("element", kept), 3)
                .Where(x => ReferenceEquals(x, kept)).Count());
            Console.WriteLine(Enumerable.Repeat(T.Seen("list", new List<int> { 1 }), 3)
                .Select(x => { x.Add(x.Count); return x.Count; }).Sum());
            """));
    }

    [Fact]
    public void ASiteWorksAgainAfterALambdaAndAnArgumentThatThrowAndInsideItself()
    {
        Parity.Intercepted(RootPrograms.Of("""
            for (var round = 0; round < 6; round++)
            {
                var (at, fails) = (round, round % 2 == 0);
                T.Run("lambda" + at, () => Enumerable.Repeat(at, 4).Select(x => T.Failed(x, fails)).Sum());
                T.Run("argument" + at, () => Enumerable.Repeat(at, 4)
                    .Where(T.Failed<Func<int, bool>>(x => x > 2, fails)).Count());
            }

            Console.WriteLine(Down(3));
            static int Down(int depth) => depth == 0
                ? 1
                : Enumerable.Repeat(depth, 2).Select(x => T.F(x) + Down(depth - 1)).Sum();
            """));
    }
}
