using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class RangeRootTests
{
    [Theory]
    [InlineData("Enumerable.Range(1, 4).Select(x => T.F(x)).Sum()")]
    [InlineData("System.Linq.Enumerable.Range(1, 4).Select(x => T.F(x)).Sum()")]
    [InlineData("global::System.Linq.Enumerable.Range(1, 4).Where(x => T.P(x)).Count()")]
    [InlineData("(Enumerable.Range(1, 4)).Select(x => T.F(x)).Count()")]
    [InlineData("((Enumerable.Range(1, 4))).Count()")]
    [InlineData("Enumerable.Range(count: 4, start: 1).Sum()")]
    [InlineData("Range(1, 4).Where(x => T.P(x)).Select(x => T.F(x)).Sum()")]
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
    public void AMethodNamedRangeOfAnotherTypeIsNoRoot()
    {
        var run = Harness.Report(RootPrograms.Printing("Mine.Range(1, 4).Select(x => T.F(x)).Sum()"));

        Assert.Empty(run.Result.GeneratedSources);
        Assert.Equal("RootTypeNotSupported", Assert.Single(ReportReader.Chains(run.Report)).Reason);
    }

    // A method group in two parentheses (in one it reads as a cast) gives a call the compiler cannot intercept.
    [Theory]
    [InlineData("((Enumerable.Range))(1, 4).Select(x => T.F(x)).Sum()")]
    [InlineData("((Range))(1, 4).Where(x => T.P(x)).Count()")]
    [InlineData("((System.Linq.Enumerable.Range))(1, 4).Count()")]
    public void ARootCallWithoutAnInterceptableLocationIsRefusedUnderTheNameOfTheRoot(string expression)
    {
        var source = RootPrograms.Printing(expression);
        var run = Harness.Report(source);

        Assert.Empty(run.Result.Diagnostics);
        Assert.Empty(run.Result.GeneratedSources);
        var chain = Assert.Single(ReportReader.Chains(run.Report));
        Assert.Equal(
            (ReportDescriptors.RefusedId, "LocationNotInterceptable", "Range"),
            (chain.Id, chain.Reason, chain.Link));
        Parity.AssertSame(Harness.Classic(source), run.Result);
    }

    [Fact]
    public void ARangeThatIsKeptInAVariableIsNoRoot()
    {
        var run = Harness.Report(RootPrograms.Of("var r = Enumerable.Range(1, 4); Console.WriteLine(r.Count());"));

        Assert.Empty(run.Result.GeneratedSources);
        Assert.Contains(ReportReader.Chains(run.Report), chain => chain.Reason == "RootTypeNotSupported");
    }

    [Theory]
    [InlineData("0", "-1")]
    [InlineData("int.MaxValue", "2")]
    [InlineData("int.MinValue", "int.MinValue")]
    [InlineData("2", "int.MaxValue")]
    public void ABadCountFailsAtTheRootCallBeforeAnyLaterArgumentIsEvaluated(string start, string count)
    {
        var call = "Enumerable.Range(" + start + ", " + count + ")";
        var run = Parity.Intercepted(RootPrograms.Running(
            call + ".Select(T.Seen<Func<int, int>>(\"selector\", x => T.F(x))).Sum()",
            call + ".Where(T.Seen<Func<int, bool>>(\"predicate\", x => T.P(x))).Count()",
            call + ".Count()"));

        Assert.DoesNotContain("seen", run.Output, StringComparison.Ordinal);
        Assert.Equal(3, run.Output.Split("System.ArgumentOutOfRangeException count").Length - 1);
    }

    [Theory]
    [InlineData("0", "0")]
    [InlineData("int.MaxValue", "0")]
    [InlineData("int.MaxValue", "1")]
    [InlineData("int.MaxValue - 2", "3")]
    [InlineData("int.MinValue", "3")]
    [InlineData("-2", "5")]
    public void EveryStateGivesTheElementsLambdaCallsAndCapacityOfSystemLinq(string start, string count)
    {
        var call = "Enumerable.Range(" + start + ", " + count + ")";

        Parity.Intercepted(RootPrograms.Running(
            call + ".Count()",
            call + ".Sum()",
            call + ".Select(x => T.F(x)).Count()",
            call + ".Select(x => T.F(x)).Select(x => x - 1).Sum()",
            "T.List(" + call + ".Select(x => T.F(x)).ToList())",
            "T.List(" + call + ".Select(x => T.F(x) + \"!\").Select(x => x.Length).ToList())",
            call + ".Where(x => T.P(x)).Count()",
            call + ".Where(x => T.P(x)).Select(x => T.F(x)).Sum()",
            "T.List(" + call + ".Where(x => T.P(x)).ToList())",
            "T.List(" + call + ".Select(x => T.F(x)).Where(x => T.P(x)).Select(x => x + 1).Where(x => x > 1).ToList())",
            call + ".Where(x => T.P(x)).Where(x => x > 1).Select(x => x + 1).Select(x => x * 2).Sum()"));
    }

    [Theory]
    [InlineData("Select((Func<int, int>)null!)", "selector")]
    [InlineData("Where((Func<int, bool>)null!)", "predicate")]
    [InlineData("Select(x => T.F(x)).Where((Func<int, bool>)null!)", "predicate")]
    [InlineData("Where(x => T.P(x)).Select((Func<int, int>)null!)", "selector")]
    public void ANullDelegateOfALaterLinkFailsAtItsLinkWithACountAndWithout(string links, string parameter)
    {
        var run = Parity.Intercepted(RootPrograms.Running(
            "Enumerable.Range(1, 3)." + links + ".Count()",
            "Enumerable.Range(1, 0)." + links + ".Count()"));

        Assert.Equal(2, run.Output.Split("System.ArgumentNullException " + parameter).Length - 1);
    }

    [Fact]
    public void ASiteWorksAgainAfterALambdaAndAnArgumentThatThrow()
    {
        Parity.Intercepted(RootPrograms.Of("""
            for (var round = 0; round < 6; round++)
            {
                var (at, fails) = (round, round % 2 == 0);
                T.Run("lambda" + at, () => Enumerable.Range(at, 4)
                    .Select(x => T.Failed(x, fails && x == at + 2)).Sum());
                T.Run("argument" + at, () => Enumerable.Range(at, 4)
                    .Where(T.Failed<Func<int, bool>>(x => x > 2, fails)).Count());
            }
            """));
    }

    [Fact]
    public void OneSiteRunsInsideItselfAndARangeRunsInsideASelectorOfARange()
    {
        Parity.Intercepted(RootPrograms.Of("""
            Console.WriteLine(Enumerable.Range(1, 4)
                .Select(x => Enumerable.Range(x, x).Where(y => T.P(y)).Sum()).Sum());
            Console.WriteLine(Down(4));
            static int Down(int depth) => depth == 0
                ? 1
                : Enumerable.Range(depth, 2).Select(x => T.F(x) + Down(depth - 1)).Sum();
            """));
    }

    [Fact]
    public void TwoSitesOfOneShapeShareTheirDocumentAndKeepTheirOwnRootCalls()
    {
        var run = Parity.Intercepted(RootPrograms.Running(
            "Enumerable.Range(1, 4).Select(x => T.F(x)).Sum()",
            "Enumerable.Range(7, 2).Select(x => T.F(x)).Sum()"));

        Assert.Single(run.GeneratedSources);
        Assert.Equal(6, Parity.InterceptorCount(run));
    }

    [Fact]
    public void ACheckedConsumerGetsTheElementsOfSystemLinqAtBothEndsOfInt()
    {
        var program = RootPrograms.Running(
            "Enumerable.Range(int.MaxValue, 1).Count()",
            "Enumerable.Range(int.MaxValue - 2, 3).Select(x => x - 1).Count()",
            "T.List(Enumerable.Range(int.MaxValue - 2, 3).Select(x => x - 1).ToList())",
            "T.List(Enumerable.Range(int.MaxValue - 2, 3).Where(x => x > 0).ToList())",
            "T.List(Enumerable.Range(int.MinValue, 3).Where(x => x < 0).ToList())",
            "Enumerable.Range(int.MaxValue - 2, 3).Sum()",
            "Enumerable.Range(int.MaxValue, 2).Count()");
        var classic = ConsumerBuild.Run(program, "-p:CheckForOverflowUnderflow=true", "-p:LinqLiteEnabled=false");
        var generated = ConsumerBuild.Run(program, "-p:CheckForOverflowUnderflow=true", "-p:LinqLiteEnabled=true");

        Assert.True(classic.ExitCode == 0, classic.BuildLog + classic.Output);
        Assert.True(generated.ExitCode == 0, generated.BuildLog + generated.Output);
        Assert.NotEmpty(generated.GeneratedFiles);
        Assert.Equal(classic.Output, generated.Output);
    }
}
