using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

// The seeded differential test: random chains built with the generator off and on must answer, throw, call and
// allocate alike, the generated side never more bytes. LINQLITE_FUZZ_SEEDS asks for more seeds, as a nightly run
// does, and LINQLITE_FUZZ_FIRST for the seed to start at, as a run that repeats a failure does.
public sealed class RandomChainTests(ITestOutputHelper output)
{
    private const int ChainsPerSeed = 64;

    private const int PullRequestSeeds = 32;

    private const int TakenPerPullRequestSeed = 19;

    public static TheoryData<int> Seeds
    {
        get
        {
            var first = Setting("LINQLITE_FUZZ_FIRST", 1);
            var data = new TheoryData<int>();
            for (var i = 0; i < Setting("LINQLITE_FUZZ_SEEDS", PullRequestSeeds); i++)
            {
                data.Add(first + i);
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Seeds))]
    public void RandomChainsDoWhatSystemLinqDoes(int seed)
    {
        var random = new Random(seed);
        var chains = new List<RandomChain>();
        for (var i = 0; i < ChainsPerSeed; i++)
        {
            chains.Add(RandomChain.Draw(random));
        }

        var input = RandomChainInput.Draw(seed);

        var outcome = RandomChainExecution.Compare(chains, input);

        output.WriteLine($"seed {seed}: {chains.Count} chains, {outcome.Intercepted} intercepted");
        Assert.True(outcome.Failures.Count == 0,
            RandomChainShrinker.Report(seed, chains, input, outcome.Failures));
        // A seed whose chains the generator all leaves alone would compare System.Linq with itself.
        var least = seed <= PullRequestSeeds ? TakenPerPullRequestSeed : ChainsPerSeed / 8;
        Assert.True(outcome.Intercepted >= least,
            $"seed {seed}: the generator took {outcome.Intercepted} of {ChainsPerSeed} chains, at least {least}");
    }

    private static int Setting(string name, int fallback) =>
        int.TryParse(Environment.GetEnvironmentVariable(name), CultureInfo.InvariantCulture, out var value)
            ? value
            : fallback;
}
