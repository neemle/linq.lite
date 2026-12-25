namespace LinqLite.Emit.Core;

// Link is the place in the chain as written; it names the locals and fields of the stage.
internal sealed record StageNode(
    int Link,
    OperatorKind Operator,
    string Input,
    string Output,
    LambdaBinding Lambda,
    Location Location)
    : LinkNode(Link, Operator, Input, Output, Location, Lambda);
