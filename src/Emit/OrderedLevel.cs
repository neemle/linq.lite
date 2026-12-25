using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// One key of an ordering: the link that gives it, its direction, its type, and whether it is the element itself. Bits
// is the width of a quiet key that sorts packed beside its index, else zero.
internal sealed record OrderedLevel(int Stage, bool Descending, bool Identity, string Key, int Bits)
{
    public CsType Type => TypeText.Parse(Key);

    public bool IsText => Key.TrimEnd('?') is "string" or "global::System.String";
}
