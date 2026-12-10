using LinqLite.Emit;

namespace LinqLite.Oracle;

internal sealed record ChainSpec(string Id, RootKind Root, UnitState State, IReadOnlyList<OperatorKind> Operators, TerminalKind Terminal, CorpusEntry Entry);
