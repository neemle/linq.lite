namespace LinqLite.Emit;

// An argument of a link after its first one, in the order of the parameters of the System.Linq method.
public sealed record StageArgument(ArgumentKind Kind, string Type, string ParamName);
