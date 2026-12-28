namespace LinqLite.Emit.Core;

// How much of a barrier's result is asked for; At and Range read their numbers from the arguments of the links.
internal enum DemandKind
{
    All,
    Range,
    At,
    First,
    Last,
    CountOnly,
    Upstream,
}
