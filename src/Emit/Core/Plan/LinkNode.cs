namespace LinqLite.Emit.Core;

// What every link gives the frame: its place as written, its element types and the argument the carrier holds.
internal abstract record LinkNode(
    int Link,
    OperatorKind Operator,
    string Input,
    string Output,
    Location Location,
    LambdaBinding? Taken)
{
    public string Local => char.ToLowerInvariant(Operator.ToString()[0]) + Operator.ToString()[1..] + Link;
}
