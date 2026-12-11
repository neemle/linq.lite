using LinqLite.Emit;

namespace LinqLite.Oracle;

internal sealed record ChainSpec(string Id, string Group, ChainFamily Family, Shape Shape, CorpusEntry Entry)
{
    public RootKind Root => Shape.Root;

    public IReadOnlyList<OperatorKind> Operators => Shape.Operators;

    public TerminalKind Terminal => Shape.Terminal;

    public FoldResult Fold => Shape.Fold;

    public bool Accepted => Shape.Accepted;

    public IEnumerable<Site> Sites => Shape.Sites;
}
