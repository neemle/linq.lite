namespace LinqLite.Emit.Core;

// Link is the place in the chain as written; it names the locals and fields of the stage.
internal sealed record StageNode(
    int Link,
    OperatorKind Operator,
    string Input,
    string Output,
    LambdaBinding Lambda,
    Location Location)
{
    public string Local => char.ToLowerInvariant(Operator.ToString()[0]) + Operator.ToString()[1..] + Link;
}
