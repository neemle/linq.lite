namespace Neemle.LinqLite.Tools;

internal readonly record struct Traced(TracedKind Kind, GuardOrigin Origin, string Tested)
{
    public static Traced Unknown { get; } = Of(TracedKind.Unknown);

    public static Traced Null { get; } = Of(TracedKind.Null);

    public static Traced Value { get; } = Of(TracedKind.Value);

    public static Traced From(SigType type, GuardOrigin origin)
    {
        var generic = type.Name.StartsWith('!') ? TracedKind.Unknown : TracedKind.Value;
        return new Traced(type.IsReference ? TracedKind.Reference : generic, origin, string.Empty);
    }

    public static Traced Of(TracedKind kind) => new(kind, GuardOrigin.None, string.Empty);
}
