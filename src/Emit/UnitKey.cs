namespace LinqLite.Emit;

internal readonly record struct UnitKey(UnitKind Kind, UnitState? Source, EquatableArray<UnitParameter> Parameters);
