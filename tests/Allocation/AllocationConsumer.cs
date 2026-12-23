namespace LinqLite.Integration.Tests;

// The one way an allocation test builds and runs a consumer program. The consumer project template of ConsumerBuild
// is shared with the functional and oracle tests of tests/Integration and sets no garbage collector property, so a
// consumer child that reads GC.GetAllocatedBytesForCurrentThread would run with the runtime default, concurrent GC
// on. With it on, the allocated-bytes counter of the measuring thread can jump with nothing allocated; the cause is in
// the section The measurement of docs/required-checks.md. The property goes in last, so it wins over any entry of a
// caller, and the call sites cannot forget it.
internal static class AllocationConsumer
{
    public static ConsumerResult Run(string program, params string[] msbuildProperties) =>
        ConsumerBuild.Run(program, [.. msbuildProperties, "-p:ConcurrentGarbageCollection=false"]);
}
