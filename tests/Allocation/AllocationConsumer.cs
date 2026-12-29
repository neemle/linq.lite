namespace LinqLite.Integration.Tests;

internal static class AllocationConsumer
{
    public static ConsumerResult Run(string program, params string[] msbuildProperties) => ConsumerBuild.Run(
        ClassicCalls.Of(program),
        [.. msbuildProperties, "-p:ConcurrentGarbageCollection=false", "-p:AllowUnsafeBlocks=true"]);
}
