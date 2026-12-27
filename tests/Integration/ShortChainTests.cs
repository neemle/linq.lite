using Xunit;

namespace LinqLite.Integration.Tests;

public static class ShortChainTests
{
    public static TheoryData<int> Parts(int lane) =>
        [.. ParallelLanes.Of(Enumerable.Range(0, ShortChainPrograms.Parts), lane)];

    public sealed class First
    {
        [Theory]
        [MemberData(nameof(Parts), 0, MemberType = typeof(ShortChainTests))]
        public void EveryShortChainCompilesWithoutDiagnosticsAndAnswersAsSystemLinqDoes(int part) => Answers(part);
    }

    public sealed class Second
    {
        [Theory]
        [MemberData(nameof(Parts), 1, MemberType = typeof(ShortChainTests))]
        public void EveryShortChainCompilesWithoutDiagnosticsAndAnswersAsSystemLinqDoes(int part) => Answers(part);
    }

    public sealed class Third
    {
        [Theory]
        [MemberData(nameof(Parts), 2, MemberType = typeof(ShortChainTests))]
        public void EveryShortChainCompilesWithoutDiagnosticsAndAnswersAsSystemLinqDoes(int part) => Answers(part);
    }

    public sealed class Fourth
    {
        [Theory]
        [MemberData(nameof(Parts), 3, MemberType = typeof(ShortChainTests))]
        public void EveryShortChainCompilesWithoutDiagnosticsAndAnswersAsSystemLinqDoes(int part) => Answers(part);
    }

    public sealed class Opaque
    {
        [Fact]
        public void EveryLinkOfAChainThatPartitionsAnOpaqueSequenceIsIntercepted()
        {
            var sites = ShortChainPrograms.OverOpaque();

            var result = Answered(sites);

            Assert.Equal(sites.Sum(site => site.Chain.Length + 1), Parity.InterceptorCount(result));
        }
    }

    private static void Answers(int part) => Answered(ShortChainPrograms.Part(part));

    private static HarnessResult Answered(IReadOnlyList<(string Chain, string Terminal)> sites)
    {
        var result = Parity.Intercepted(ShortChainPrograms.Source(sites), left: ShortChainPrograms.Left(sites));

        Assert.Null(result.Failure);
        return result;
    }
}
