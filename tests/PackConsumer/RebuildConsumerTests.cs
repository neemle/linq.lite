// A default build leaves the compiler server running with the generator loaded; the next build must see the edit.
using LinqLite.Integration.Tests;
using Xunit;

namespace LinqLite.PackConsumer.Tests;

public sealed class RebuildConsumerTests(Candidate candidate)
{
    [Fact]
    public void TheSecondBuildThroughTheSharedCompilerServerReflectsTheEdit()
    {
        var first = ListChainPrograms.Source("WhereSelectSum", 5);
        var second = ListChainPrograms.Source("SelectWhereSelectToList", 5);
        using var consumer = new Consumer(candidate);

        var before = BuildAndRun(consumer, first);
        var after = BuildAndRun(consumer, second);

        Assert.Equal(Off(first), before);
        Assert.Equal(Off(second), after);
        Assert.NotEqual(before, after);
        Assert.NotEqual(0, consumer.Generated(Consumer.App));
    }

    private static string BuildAndRun(Consumer consumer, string program)
    {
        consumer.WriteApp(program);
        var log = consumer.Compile("build", Consumer.App, "-v:normal");

        Assert.Contains("server processed compilation", log, StringComparison.Ordinal);
        return consumer.Run(Consumer.App);
    }

    private string Off(string program)
    {
        var off = OffAndOn.Once(candidate, consumer => consumer.WriteApp(program), Consumer.App, OffAndOn.Off);

        Assert.Equal(0, off.Generated);
        return off.Output;
    }
}
