namespace LinqLite.Integration.Tests;

internal static class AllocationConsumer
{
    public static ConsumerResult Run(string program, params string[] msbuildProperties) =>
        ConsumerBuild.Run(program, [.. msbuildProperties, "-p:ConcurrentGarbageCollection=false"]);
}
