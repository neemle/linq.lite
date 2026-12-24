using System.Collections.Concurrent;

namespace LinqLite.Emit;

internal sealed class UnitInterner
{
    private readonly ConcurrentDictionary<UnitKey, UnitState> _states = new();

    public UnitState Intern(UnitKind kind, IUnitRule rule, UnitState? source, params UnitParameter[] parameters) =>
        _states.GetOrAdd(new UnitKey(kind, source, [.. parameters]), key => new UnitState(key, rule));
}
