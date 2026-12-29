namespace LinqLite.Emit.Core;

// The one record passed between the roles. Window and Elided name link positions; empty means none.
internal readonly record struct Capabilities(
    CountCost Count,
    AccessKind Access,
    ElementOrder Order,
    int Parts = 1,
    EquatableArray<int> Window = default,
    EquatableArray<int> Elided = default,
    LinqCount LinqCount = LinqCount.Cheap,
    Gather Gather = Gather.Exact);
