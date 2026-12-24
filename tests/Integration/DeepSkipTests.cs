using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class DeepSkipTests
{
    [Fact]
    public void EveryChainWithManySkipsEqualsSystemLinqForEveryMixOfCountsThatCutAndCountsThatDoNot()
    {
        var result = Parity.Intercepted(DeepSkipPrograms.Source());

        Assert.Null(result.Failure);
        Assert.Equal(DeepSkipPrograms.Interceptors, Parity.InterceptorCount(result));
    }

    [Theory]
    [InlineData("WK", TerminalKind.Count)]
    [InlineData("WK", TerminalKind.Sum)]
    [InlineData("WK", TerminalKind.ToList)]
    [InlineData("WK", TerminalKind.First)]
    [InlineData("WK", TerminalKind.Last)]
    [InlineData("WKS", TerminalKind.Count)]
    [InlineData("WKS", TerminalKind.ToArray)]
    [InlineData("WKS", TerminalKind.ElementAt)]
    [InlineData("WKS", TerminalKind.Last)]
    [InlineData("WKSK", TerminalKind.Sum)]
    [InlineData("WKSK", TerminalKind.Single)]
    public void TheTextGrowsNoFasterThanTheLinks(string links, TerminalKind kind)
    {
        var (four, eight, sixteen) = (Size(links, kind, 4), Size(links, kind, 8), Size(links, kind, 16));

        Assert.True(sixteen - eight <= (eight - four) * 9 / 4, four + " " + eight + " " + sixteen);
    }

    [Theory]
    [InlineData(TerminalKind.Last)]
    [InlineData(TerminalKind.LastOrDefault)]
    public void TheTextOfLastBehindSkipsThatSelectsSeparateGrowsNoFasterThanTheLinks(TerminalKind kind)
    {
        var (four, eight, sixteen) = (Behind(kind, 4), Behind(kind, 8), Behind(kind, 16));

        Assert.True(sixteen - eight <= (eight - four) * 9 / 4, four + " " + eight + " " + sixteen);
    }

    private static int Behind(TerminalKind kind, int times)
    {
        var plan = EmitterPlans.Build("W" + string.Concat(Enumerable.Repeat("KS", times)), kind);
        Assert.True(Emitter.Check(plan).Accepted);
        return Emitter.Emit(plan).Render().Length;
    }

    private static int Size(string links, TerminalKind kind, int times)
    {
        var plan = EmitterPlans.Build(string.Concat(Enumerable.Repeat(links, times)), kind);
        Assert.True(Emitter.Check(plan).Accepted);
        return Emitter.Emit(plan).Render().Count(character => character == ';');
    }
}
