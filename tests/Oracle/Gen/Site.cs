using LinqLite.Emit;

namespace LinqLite.Oracle;

internal sealed record Site(RootKind Root, string Text, int Operators, RefusalReason? Refusal, string Link)
{
    public bool Accepted => Refusal is null;

    public int Interceptors => Operators + (RootTraits.Generated(Root) ? 2 : 1);

    public string LinkText => Link.Length == 0 ? "-" : Link;
}
