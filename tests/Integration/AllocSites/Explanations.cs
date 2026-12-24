using System.Collections.Immutable;

namespace LinqLite.Integration;

public static class Explanations
{
    public const string None = "UNEXPLAINED";

    private const string Linq = "System.Linq.Enumerable::";

    private const string Marshal = "System.Runtime.InteropServices.CollectionsMarshal::SetCount";

    private static readonly Guard EmptySlot = new(GuardKind.NullTest, GuardSource.Slot, true, true);

    private static readonly Guard EmptySpare = new(GuardKind.NullTest, GuardSource.InstanceField, true, true);

    private static readonly Guard EmptyCache = new(GuardKind.NullTest, GuardSource.StaticField, false, true);

    public static ImmutableArray<Explanation> Proposed { get; } =
    [
        new("carrier under an empty slot", new SiteShape(SiteKind.Creation, TypeCategory.Generated),
            "the chain object is created only when its slot holds none", EmptySlot),
        new("next level under an empty spare", new SiteShape(SiteKind.Creation, TypeCategory.Generated),
            "the next object of the chain is created only when the one below holds no spare", EmptySpare),
        new("result list of ToList",
            new SiteShape(SiteKind.Creation, TypeCategory.External, "System.Collections.Generic.List`1"),
            "the list the caller asked for"),
        new("backing array of the result list", new SiteShape(SiteKind.AllocatingCall, TypeCategory.None, Marshal),
            "the array inside the list the caller asked for"),
        new("result array of ToArray",
            new SiteShape(SiteKind.AllocatingCall, TypeCategory.None, "System.GC::AllocateUninitializedArray"),
            "the array the caller asked for"),
        new("exception on a throw-only path", new SiteShape(SiteKind.Creation, TypeCategory.Exception),
            "an exception exists only on a path that throws", ThrowOnly: true),
        new("cached failure message, the call that provokes it",
            new SiteShape(SiteKind.AllocatingCall, TypeCategory.None, Linq),
            "read once from System.Linq and kept", EmptyCache),
        new("cached failure message, its text", new SiteShape(SiteKind.StringBuilding, TypeCategory.None),
            "read once from System.Linq and kept", EmptyCache),
        new("cached failure message, the array that provokes it",
            new SiteShape(SiteKind.AllocatingCall, TypeCategory.None, "System.GC::AllocateArray"),
            "a two-element source that makes System.Linq raise the message", EmptyCache),
        new("cached lambda", new SiteShape(SiteKind.DelegateCreation, TypeCategory.None),
            "a delegate without captured state is created once and kept", EmptyCache),
        new("closure class of a cached lambda", new SiteShape(SiteKind.Creation, TypeCategory.Closure),
            "one instance per type, made by its initializer"),
        new("System.Linq fallback", new SiteShape(SiteKind.AllocatingCall, TypeCategory.None, Linq),
            "a source that is no carrier is answered by System.Linq"),
        new("pool rent of the list builder",
            new SiteShape(SiteKind.AllocatingCall, TypeCategory.None, "System.Buffers.ArrayPool`1::Rent"),
            "a pooled array, allocated only when the pool has none"),
        new("user delegate invocation", new SiteShape(SiteKind.UserDelegate, TypeCategory.None),
            "the caller's own code; what it allocates is the caller's"),
    ];

    public static string Label(LocalSite site, BlockFlags flags) =>
        Proposed.FirstOrDefault(entry => entry.Matches(site, flags))?.Name ?? None;
}
