namespace Neemle.LinqLite.Tools;

internal sealed record Guard(GuardKind Kind, GuardOrigin Origin, bool Absent, string Tested)
{
    public const string CreatedType = "the created type";

    public const string OtherType = "another type";

    public static Guard Unconditional { get; } = Plain(GuardKind.Unconditional);

    public static Guard Value { get; } = Plain(GuardKind.ValueTest);

    public static Guard Handler { get; } = Plain(GuardKind.ExceptionHandler);

    public static Guard Unrecognised { get; } = Plain(GuardKind.Unrecognised);

    public string Text => Kind switch
    {
        GuardKind.Unconditional => "unconditional",
        GuardKind.ExceptionHandler => "exception handler",
        GuardKind.ValueTest => "value test",
        GuardKind.NullTest => "null test: a value from " + From + (Absent ? " is null" : " is not null"),
        GuardKind.TypeTest => "type test of a value from " + From + ": " + Tested
            + (Absent ? " not found" : " found"),
        _ => "unrecognised guard",
    };

    private string From => Origin switch
    {
        GuardOrigin.Slot => "a slot",
        GuardOrigin.InstanceField => "an instance field",
        GuardOrigin.StaticField => "a static field",
        GuardOrigin.GeneratedCall => "a generated call result",
        _ => "an argument",
    };

    public static Guard Null(GuardOrigin origin, bool isNull) =>
        new(GuardKind.NullTest, origin, isNull, string.Empty);

    public static Guard TypeOf(GuardOrigin origin, bool notFound, string tested) =>
        new(GuardKind.TypeTest, origin, notFound, tested);

    public Guard For(string created) => Kind == GuardKind.TypeTest
        ? this with { Tested = Tested == created ? CreatedType : OtherType }
        : this;

    private static Guard Plain(GuardKind kind) => new(kind, GuardOrigin.None, false, string.Empty);
}
