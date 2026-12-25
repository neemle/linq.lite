namespace LinqLite.Emit.Core;

// The link that ends a segment: it sees every element before it pushes one.
internal sealed record BarrierNode(
    int Link,
    OperatorKind Operator,
    string Input,
    string Output,
    Location Location,
    LambdaBinding? Lambda = null)
    : LinkNode(Link, Operator, Input, Output, Location, Lambda);
