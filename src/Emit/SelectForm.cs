namespace LinqLite.Emit;

// How the terminal behind a Select reaches the carrier: by its name, through an interface, or element by element.
internal sealed record SelectForm(Terminal? Declared, bool ThroughInterface, bool Stepped)
{
    public static readonly SelectForm Named = new(null, false, false);

    public static SelectForm Fused(Terminal? declared) => new(declared, true, false);

    public static SelectForm ByElement(Terminal declared) => new(declared, true, true);
}
