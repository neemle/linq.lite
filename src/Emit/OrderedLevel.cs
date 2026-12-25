using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// One key of an ordering: the link that gives it, its direction, its type, and whether it is the element itself.
internal sealed record OrderedLevel(int Stage, bool Descending, bool Identity, string Key)
{
    public CsType Type => TypeText.Parse(Key);

    public bool IsText => Key.TrimEnd('?') is "string" or "global::System.String";
}
