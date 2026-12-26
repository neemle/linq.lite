using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

// Builds a batch of chains with the generator off and on, runs both and names the chains that differ.
internal static class RandomChainExecution
{
    private const int Confirmations = 40;

    public static RandomChainOutcome Compare(IReadOnlyList<RandomChain> chains, RandomChainInput input)
    {
        var program = RandomChainProgram.Write(chains);
        var reference = Harness.Image(program, input.Level, generated: false);
        Assert.True(reference.Errors.IsEmpty,
            "The random program is not C#:\n" + Errors(program, reference));
        Assert.False(RandomChainLoaded.HoldsInterceptor(reference.Image), "The reference holds an interceptor.");
        var generated = Harness.Image(program, input.Level, generated: true);
        var intercepted = generated.Report.Count(one => one.Id == ReportDescriptors.InterceptedId);
        if (generated.Errors.IsEmpty)
        {
            Assert.Equal(intercepted > 0, RandomChainLoaded.HoldsInterceptor(generated.Image));
            return new RandomChainOutcome(Differing(chains.Count, reference, generated, input), intercepted);
        }

        return chains.Count == 1
            ? new([new(0, RandomChainFailureKind.Build, generated.Errors[0].ToString())], intercepted)
            : Halves(chains, input);
    }

    private static List<RandomChainFailure> Differing(int count, EmittedImage reference, EmittedImage generated,
        RandomChainInput input)
    {
        using var expected = new RandomChainLoaded(reference.Image);
        using var actual = new RandomChainLoaded(generated.Image);
        var failures = new List<RandomChainFailure>();
        for (var i = 0; i < count; i++)
        {
            var failure = Behaviour(i, expected, actual, input) ?? Bytes(i, expected, actual, input);
            if (failure is not null)
            {
                failures.Add(failure);
            }
        }

        return failures;
    }

    // Each error with the line it stands on, the first few.
    private static string Errors(string program, EmittedImage image)
    {
        var lines = program.Split('\n');
        return string.Join("\n", image.Errors.Take(8).Select(error =>
            error + "\n    " + lines[error.Location.GetLineSpan().StartLinePosition.Line].Trim()));
    }

    // One chain the generator cannot build fails the whole program, so the batch is built again in two parts.
    private static RandomChainOutcome Halves(IReadOnlyList<RandomChain> chains, RandomChainInput input)
    {
        var half = chains.Count / 2;
        var first = Compare([.. chains.Take(half)], input);
        var second = Compare([.. chains.Skip(half)], input);
        return new RandomChainOutcome(
            [.. first.Failures, .. second.Failures.Select(one => one with { Index = one.Index + half })],
            first.Intercepted + second.Intercepted);
    }

    private static RandomChainFailure? Behaviour(int chain, RandomChainLoaded expected, RandomChainLoaded actual,
        RandomChainInput input)
    {
        var off = expected.Run(chain);
        var on = actual.Run(chain);
        var runs = input.Sources.Select(codes => (Codes: codes, At: 0))
            .Concat(RandomChainInput.Throwing.Select(one => (Codes: input.Sources[one.Source], one.At)));
        foreach (var (codes, at) in runs)
        {
            var wanted = off(codes, input.Second, at);
            var got = on(codes, input.Second, at);
            if (wanted != got)
            {
                return new(chain, RandomChainFailureKind.Behaviour,
                    $"size {codes.Length}, lambda call {at} throws\n  System.Linq: {wanted}\n  generated:   {got}");
            }
        }

        return null;
    }

    // A run that throws is not measured: its extra bytes are a recorded limitation, not a failure.
    private static RandomChainFailure? Bytes(int chain, RandomChainLoaded expected, RandomChainLoaded actual,
        RandomChainInput input)
    {
        var off = expected.Measure(chain);
        var on = actual.Measure(chain);
        foreach (var codes in input.Sources)
        {
            var wanted = off(codes, input.Second);
            var got = on(codes, input.Second);
            for (var round = 0; got > wanted && wanted >= 0 && round < Confirmations; round++)
            {
                wanted = Math.Min(wanted, off(codes, input.Second));
                got = Math.Min(got, on(codes, input.Second));
            }

            if (got > wanted && wanted >= 0)
            {
                return new(chain, RandomChainFailureKind.Bytes,
                    $"size {codes.Length}: System.Linq {wanted} bytes, generated {got} bytes");
            }
        }

        return null;
    }
}
