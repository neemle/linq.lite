namespace LinqLite.Emit.Core;

// What every link gives the frame: place, types, arguments, the return type and the law over an empty array.
internal abstract record LinkNode(
    int Link,
    OperatorKind Operator,
    string Input,
    string Output,
    Location Location,
    EquatableArray<LinkArgument> Arguments)
{
    public EmptyAnswer OnEmptyArray { get; init; } = EmptyAnswer.AnswersEmpty;

    public string? Returns { get; init; }

    public string Local => char.ToLowerInvariant(Operator.ToString()[0]) + Operator.ToString()[1..] + Link;

    public string LocalOf(int argument) => argument == 0 ? Local : Local + "_" + argument;
}
