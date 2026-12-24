namespace LinqLite.Emit;

// LinqMajor is the major version of the System.Linq the consumer references; InlineArrays, whether its C# has them.
public sealed record Terminal(
    TerminalKind Kind,
    string ResultType,
    Location Location,
    EquatableArray<TerminalArgument> Arguments = default,
    string? SourceElement = null,
    int LinqMajor = 10,
    bool InlineArrays = true);
