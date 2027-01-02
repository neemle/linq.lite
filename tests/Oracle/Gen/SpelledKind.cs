namespace LinqLite.Oracle;

// How a chain written by hand spells its source and elements; in a template @ stands for the expression it takes.
internal sealed record SpelledKind(string Name)
{
    public string Item { get; init; } = "v => v";

    public string Key { get; init; } = "@";

    public string Selected { get; init; } = "@";

    public string SelectedKey { get; init; } = "@";

    public string Accumulator { get; init; } = "@";

    public string AccumulatorKey { get; init; } = "@";

    public string Result { get; init; } = "@";

    public bool Narrows { get; init; }

    public string? Held { get; init; }

    public string Receiver { get; init; } = "source";

    public string Witness { get; init; } = "source";

    public bool Guarded { get; init; } = true;

    public string Members { get; init; } = string.Empty;

    public string TypeParameter { get; init; } = string.Empty;

    public string Constraint { get; init; } = string.Empty;

    public string Parameters { get; init; } = string.Empty;

    public IReadOnlyList<string> Instantiations { get; init; } = [];

    public string Skipped { get; init; } = "1";

    public string Index { get; init; } = "1";

    public string Beyond { get; init; } = "9";

    public static string Of(string template, string expression) =>
        template.Replace("@", expression, StringComparison.Ordinal);
}
