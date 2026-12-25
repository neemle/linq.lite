using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// One key of an ordering; Packable says the key is quiet and of 32 bits, Given its comparer.
internal sealed record OrderedLevel(int Stage, bool Descending, bool Identity, string Key, bool Packable, string? Given)
{
    public SortKey Order { get; init; }

    public bool Signed { get; init; }

    public CsType Type => TypeText.Parse(Key);

    public bool IsText => Key.TrimEnd('?') is "string" or "global::System.String";
}
