namespace LinqLite.Emit;

// Consumed is the element text the link reads, where it differs from what is made; Viewed, where the type is wider.
public sealed record Stage(
    OperatorKind Operator,
    ArgumentKind ArgumentKind,
    string ArgumentType,
    string ResultElementType,
    Location Location,
    RootKind? OperandRoot = null,
    string? Consumed = null,
    bool Viewed = false,
    Location? OperandLocation = null,
    OperandShape OperandShape = OperandShape.Open)
{
    public string? ParamName { get; init; }

    public string? SourceName { get; init; }

    public EquatableArray<string> TypeArguments { get; init; }

    public EquatableArray<StageArgument> Rest { get; init; }

    public bool Quiet { get; init; }

    public QuietWidth Width { get; init; }

    public SortKey SortKey { get; init; }

    public bool SignedKey { get; init; }

    public OperatorKind? Origin { get; init; }

    public bool Upcast { get; init; }

    public InlinedLambda? Inline { get; init; }

    public bool ErasedKey { get; init; }

    // The link was bound to the overload over T[], so its interceptor takes T[] as the call does.
    public bool OverArray { get; init; }
}
