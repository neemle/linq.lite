namespace LinqLite.Integration.Tests;

// Shortens a failing chain while it keeps failing the same way, and writes the report of a seed's failures.
internal static class RandomChainShrinker
{
    private const int Shortened = 3;

    public static string Report(int seed, IReadOnlyList<RandomChain> chains, RandomChainInput input,
        IReadOnlyList<RandomChainFailure> failures)
    {
        var lines = new List<string>
        {
            $"seed {seed} ({input.Level}): {failures.Count} chain(s) differ from System.Linq.",
            $"Repeat with LINQLITE_FUZZ_FIRST={seed} LINQLITE_FUZZ_SEEDS=1.",
        };
        foreach (var (failure, at) in failures.Select((failure, at) => (failure, at)))
        {
            var chain = chains[failure.Index];
            lines.Add($"chain {failure.Index}, {failure.Kind}: {Describe(chain)}");
            if (at < Shortened)
            {
                lines.Add(Shortest(chain, failure, input));
            }
        }

        return string.Join("\n", lines);
    }

    private static string Describe(RandomChain chain)
    {
        var text = RandomChainText.Of(chain);
        return $"({text.Parameter} s = {text.Build}) => {text.Expression}";
    }

    private static string Shortest(RandomChain chain, RandomChainFailure failure, RandomChainInput input)
    {
        var current = (Chain: chain, Detail: failure.Detail);
        var found = true;
        while (found)
        {
            found = false;
            foreach (var candidate in Shorter(current.Chain))
            {
                var same = RandomChainExecution.Compare([candidate], input).Failures
                    .FirstOrDefault(one => one.Kind == failure.Kind);
                if (same is not null)
                {
                    current = (candidate, same.Detail);
                    found = true;
                    break;
                }
            }
        }

        return $"  shortest: {Describe(current.Chain)}\n  {current.Detail}";
    }

    private static IEnumerable<RandomChain> Shorter(RandomChain chain)
    {
        for (var i = 0; i < chain.Links.Length; i++)
        {
            yield return chain with { Links = chain.Links.RemoveAt(i) };
        }

        if (chain.Terminal != RandomChain.PlainCount)
        {
            yield return chain with { Terminal = RandomChain.PlainCount };
        }

        if (chain.Terminal >= 0)
        {
            yield return chain with { Terminal = RandomChain.PlainArray };
        }

        if (chain.Source != RandomChainSource.Array)
        {
            yield return chain with { Source = RandomChainSource.Array };
        }

        if (chain.Captures)
        {
            yield return chain with { Captures = false };
        }
    }
}
