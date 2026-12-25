using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// One key of an ordering; Bits is the width of a quiet key sorted packed with its index, Given its comparer.
internal sealed record OrderedLevel(int Stage, bool Descending, bool Identity, string Key, int Bits, string? Given)
{
    public SortKey Order { get; init; }

    public bool Signed { get; init; }

    public CsType Type => TypeText.Parse(Key);

    public bool IsText => Key.TrimEnd('?') is "string" or "global::System.String";
}
