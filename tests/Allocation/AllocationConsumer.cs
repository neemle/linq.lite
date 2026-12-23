namespace LinqLite.Integration.Tests;

// The one way an allocation test builds and runs a consumer program. The consumer project template of ConsumerBuild
// is shared with the functional and oracle tests of tests/Integration and sets no garbage collector property, so a
// consumer child that reads GC.GetAllocatedBytesForCurrentThread would run with the runtime default, concurrent GC
// on. With it on, a background collection voids the allocation context of every thread without taking its unused
// part out of the allocated-bytes counter (background_mark_phase ends with repair_allocation_contexts(FALSE) in
// src/coreclr/gc/gc.cpp of dotnet/runtime), so the counter of the measuring thread can jump once with no allocation.
// The property goes in last, so it wins over any entry of a caller, and the call sites cannot forget it.
internal static class AllocationConsumer
{
    public static ConsumerResult Run(string program, params string[] msbuildProperties) =>
        ConsumerBuild.Run(program, [.. msbuildProperties, "-p:ConcurrentGarbageCollection=false"]);
}
