namespace LinqLite.Emit;

internal readonly record struct UnitEdge(
    UnitState Next,
    bool MayCollapse = false,
    bool MayKeepSource = false,
    bool SplitsAnswers = false);
