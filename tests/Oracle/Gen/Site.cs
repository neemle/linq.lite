using LinqLite.Emit;

namespace LinqLite.Oracle;

internal sealed record Site(RootKind Root, string Text, int Operators, RefusalReason? Refusal, string Link)
{
    public bool Accepted => Refusal is null;

    public string LinkText => Link.Length == 0 ? "-" : Link;
}
