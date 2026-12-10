#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

internal static partial class Program
{
    [CorpusEntry]
    static void ConcatPureCollectionEffects()
    {
        LoudKey[] first = [new(false)];
        LoudKey[] second = [new(false)];
        LoudKey quiet = new(false);
        LoudKey thrower = new(true);
        PureCollectionLazy(first, quiet, thrower);
        PureCollectionDirect(first, second, quiet, thrower);
        PureCollectionControls(first, second, quiet);
    }

    static void PureCollectionLazy(LoudKey[] first, LoudKey quiet, LoudKey thrower)
    {
        LoudKey[]? none = null;
        Outcome("pure-lazy-null-source-throwing",
            () => Show(none!.Where(x => true).Concat(new HashSet<LoudKey> { thrower }.Where(x => true)).ToArray()));
        Value("pure-lazy-null-source-throwing-log", TakeLog());
        Outcome("pure-lazy-null-source-logging",
            () => Show(none!.Where(x => true).Concat(new HashSet<LoudKey> { quiet }.Where(x => true)).Count()));
        Value("pure-lazy-null-source-logging-log", TakeLog());
        Outcome("pure-lazy-valid-logging",
            () => Show(first.Where(x => true).Concat(new HashSet<LoudKey> { quiet }.Where(x => true)).Count()));
        Value("pure-lazy-valid-logging-log", TakeLog());
    }

    static void PureCollectionDirect(LoudKey[] first, LoudKey[] second, LoudKey quiet, LoudKey thrower)
    {
        LoudKey[]? none = null;
        Outcome("pure-direct-null-first-throwing",
            () => Show(none!.Concat(second).Concat(new HashSet<LoudKey> { thrower }).Count()));
        Value("pure-direct-null-first-throwing-log", TakeLog());
        Outcome("pure-direct-null-first-logging",
            () => Show(none!.Concat(second).Concat(new HashSet<LoudKey> { quiet }).Count()));
        Value("pure-direct-null-first-logging-log", TakeLog());
        Outcome("pure-direct-lead-null-source-logging",
            () => Show(none!.Where(x => true).Concat(new HashSet<LoudKey> { quiet }).Count()));
        Value("pure-direct-lead-null-source-logging-log", TakeLog());
        Outcome("pure-direct-valid-logging",
            () => Show(first.Concat(second).Concat(new HashSet<LoudKey> { quiet }).Count()));
        Value("pure-direct-valid-logging-log", TakeLog());
    }

    static void PureCollectionControls(LoudKey[] first, LoudKey[] second, LoudKey quiet)
    {
        LoudKey[]? none = null;
        Outcome("pure-list-null-first",
            () => Show(none!.Concat(second).Concat(new List<LoudKey> { quiet }).Count()));
        Value("pure-list-null-first-log", TakeLog());
        Outcome("pure-list-lazy-null-source",
            () => Show(none!.Where(x => true).Concat(new List<LoudKey> { quiet }.Where(x => true)).Count()));
        Value("pure-list-lazy-null-source-log", TakeLog());
        Outcome("pure-list-valid", () => Show(first.Concat(second).Concat(new List<LoudKey> { quiet }).Count()));
        Value("pure-list-valid-log", TakeLog());
        Outcome("pure-empty-set-null-first",
            () => Show(none!.Concat(second).Concat(new HashSet<LoudKey>()).Count()));
        Value("pure-empty-set-null-first-log", TakeLog());
    }
}
