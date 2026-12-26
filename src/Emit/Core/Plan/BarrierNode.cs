namespace LinqLite.Emit.Core;

// The link that ends a segment, with the links behind it that it takes in and how much of its result is asked for.
internal sealed record BarrierNode(
    int Link,
    OperatorKind Operator,
    string Input,
    string Output,
    Location Location,
    EquatableArray<LinkArgument> Arguments = default,
    DemandKind Demand = DemandKind.All,
    EquatableArray<BarrierNode> Absorbed = default)
    : LinkNode(Link, Operator, Input, Output, Location, Arguments);
