using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class AllocationConsumerTests
{
    // The read-back of the mode the child process really runs in, not of the property that was passed: the setting of
    // AllocationConsumer reaches the consumer child, so its allocated-bytes counter is not exposed to the background
    // collection that voids allocation contexts.
    [Fact]
    public void AConsumerChildBuiltThroughTheAllocationEntryRunsWithConcurrentGarbageCollectionOff()
    {
        var result = AllocationConsumer.Run(
            "Console.WriteLine(GC.GetConfigurationVariables()[\"ConcurrentGC\"]);\n",
            "-p:Configuration=Release");

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        Assert.Equal("False", result.Output.Trim());
    }
}
