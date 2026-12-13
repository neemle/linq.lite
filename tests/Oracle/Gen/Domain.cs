namespace LinqLite.Oracle;

internal sealed record Domain(string Name, string Type, string Maker, bool Reference = false)
{
    public static readonly Domain Int = new("int", "int", string.Empty);

    public static readonly Domain Text = new("string", "string", "Trace.MakeString", true);

    public static readonly Domain Box = new("Box", "Box", "Trace.MakeBox", true);

    public static readonly Domain Nullable = new("nullable", "int?", "Trace.MakeNullable");

    public static readonly Domain Tracked = new("Tracked", "Tracked", "Trace.MakeTracked");

    public static readonly IReadOnlyList<Domain> Cycle = [Int, Text, Box, Nullable, Tracked];

    public static readonly IReadOnlyList<Domain> Others = [Text, Box, Nullable, Tracked];

    public string Make(string number) => Maker.Length == 0 ? number : Maker + "(" + number + ")";

    public Domain Next => Cycle[(Cycle.ToList().IndexOf(this) + 1) % Cycle.Count];
}
