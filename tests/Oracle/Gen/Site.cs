using LinqLite.Emit;

namespace LinqLite.Oracle;

internal sealed record Site(RootKind Root, string Text, int Operators, RefusalReason? Refusal, string Link)
{
    public bool Accepted => Refusal is null;

    // The calls of Range or Repeat that stand as operands of this chain.
    public int Generated { get; init; }

    public int Interceptors => Operators + (RootTraits.Generated(Root) ? 2 : 1) + Generated;

    public string LinkText => Link.Length == 0 ? "-" : Link;
}
