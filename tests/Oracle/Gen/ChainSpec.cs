using LinqLite.Emit;

namespace LinqLite.Oracle;

internal sealed record ChainSpec(string Id, string Group, ChainFamily Family, RootKind Root, IReadOnlyList<OperatorKind> Operators, TerminalKind Terminal, CorpusEntry Entry)
{
    public Shape Shape => new(Root, Operators, Terminal);

    public FoldResult Fold => UnitTable.Fold(Root, Operators, Terminal);
}
