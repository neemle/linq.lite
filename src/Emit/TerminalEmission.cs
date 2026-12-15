namespace LinqLite.Emit;

public enum TerminalEmission
{
    FusedCount,
    FusedSum,
    FusedToList,
    FusedCountPredicate,
    FusedAnyPredicate,
    FusedAllPredicate,
    AnyCheapLength,
    AnyFirstPass,
    FirstFound,
    FirstOrDefaultFound,
    LastFromEnd,
    LastOrDefaultFromEnd,
    LastAtEnd,
    LastOrDefaultAtEnd,
    LastFullScan,
    LastOrDefaultFullScan,
    FirstMatch,
    FirstOrDefaultMatch,
    LastMatch,
    LastOrDefaultMatch,
    SingleElement,
    SingleOrDefaultElement,
    SingleMatch,
    SingleOrDefaultMatch,
}
