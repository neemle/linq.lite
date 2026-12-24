namespace LinqLite.Integration;

public sealed record Guard(GuardKind Kind, GuardSource Source, bool GeneratedType, bool WhenNull)
{
    public static Guard Unconditional { get; } = new(GuardKind.Unconditional, GuardSource.None, false, false);

    public static Guard Handler { get; } = new(GuardKind.ExceptionHandler, GuardSource.None, false, false);

    public static Guard Unrecognised { get; } = new(GuardKind.Unrecognised, GuardSource.None, false, false);

    public string Text => Kind switch
    {
        GuardKind.Unconditional => "unconditional",
        GuardKind.ExceptionHandler => "exception handler",
        GuardKind.NullTest => "when " + Value + (WhenNull ? " is null" : " is not null"),
        _ => "unrecognised guard",
    };

    private string Value => Source switch
    {
        GuardSource.Slot => "a value taken from a slot",
        GuardSource.InstanceField => "an instance field",
        GuardSource.StaticField => "a static field",
        _ => "a generated call result",
    } + (GeneratedType ? " of a generated type" : string.Empty);
}
