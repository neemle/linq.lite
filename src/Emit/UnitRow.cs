using System.Collections.Generic;

namespace LinqLite.Emit;

internal sealed record UnitRow(
    UnitKind Kind,
    string? ReferenceClass,
    IReadOnlyDictionary<OperatorKind, UnitKind> Transitions,
    IReadOnlyDictionary<TerminalKind, UnitAnswer> Answers);
