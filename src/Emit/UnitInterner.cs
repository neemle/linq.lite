using System;
using System.Collections.Concurrent;

namespace LinqLite.Emit;

internal sealed class UnitInterner
{
    private readonly ConcurrentDictionary<UnitKey, UnitState> _states = new();

    private readonly ConcurrentDictionary<UnitKind, IUnitRule> _rules = new();

    // A kind has one rule: the key holds no rule, so a second one would silently answer as the first.
    public UnitState Intern(UnitKind kind, IUnitRule rule, UnitState? source, params UnitParameter[] parameters) =>
        ReferenceEquals(_rules.GetOrAdd(kind, rule), rule)
            ? _states.GetOrAdd(new UnitKey(kind, source, [.. parameters]), key => new UnitState(key, rule))
            : throw new InvalidOperationException("The kind " + kind + " already has another rule.");
}
