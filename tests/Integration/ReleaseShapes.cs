namespace LinqLite.Integration.Tests;

internal static class ReleaseShapes
{
    public const int LongestChain = 5;

    public static readonly string[] Terminals =
        [
            "Count", "Sum", "ToList", "CountPredicate", "AnyPredicate", "AllPredicate", "Any", "First",
            "FirstOrDefault", "Last", "LastOrDefault", "FirstPredicate", "FirstOrDefaultPredicate", "LastPredicate",
            "LastOrDefaultPredicate", "Single", "SingleOrDefault", "SinglePredicate", "SingleOrDefaultPredicate",
            "ElementAt", "ElementAtOrDefault", "Contains", "ToArray", "Min", "Max", "Aggregate", "AggregateSeed",
            "AggregateSelector",
        ];

    public static bool OverInt(string terminal) => terminal is "Sum" or "Min" or "Max";

    public static IEnumerable<string> Sequences() =>
        Spelled(Enumerable.Range(1, LongestChain), 'W', 'S').Concat(Windows()).Concat(Selected()).Concat(Filtered())
            .Concat(SkipTaking()).Concat(Indexed()).Concat(CountedIndexes.Concat(Counted()).Distinct());

    // Skip and Take behind an index link and behind a Select of one, then each edge of their states.
    private static IEnumerable<string> Counted() =>
    [
        "XK", "XT", "YK", "YT", "XSK", "XST", "YSK", "XKK", "XKT", "XTK", "XKS", "XKW", "XWK", "XSKS", "XSKW", "XSTK",
        "YKSK", "YSKSK",
    ];

    public static bool HoldsAnIndex(string operators) => operators.Contains('X') || operators.Contains('Y');

    private static IEnumerable<string> Indexed() =>
        from length in Enumerable.Range(1, LongestChain)
        from number in Enumerable.Range(0, 1 << (2 * length))
        let chain = string.Concat(Enumerable.Range(0, length).Select(link => "WSXY"[(number >> (2 * link)) & 3]))
        where HoldsAnIndex(chain)
        select chain;

    // Every sequence up to three links with a count beside an index form, then two of four links.
    private static readonly string[] CountedIndexes =
        [.. IndexChains.Of("WSXYKT", 3).Where(chain => chain.Any(link => link is 'K' or 'T')), "WKSX", "SWTY"];

    private static readonly string[] Added =
        ["A", "P", .. IndexChains.Of("WSXYKTAP", 3).Where(chain => chain.Any(link => link is 'A' or 'P'))];

    public static bool Maps(string operators) => operators.Contains('S') || operators.Contains('Y');

    // The where after a window: every sequence up to three links that holds a count and a Where after it, then for
    // each further edge of its states the first sequence of four or five links that ends with it.
    private static IEnumerable<string> Filtered() =>
    [
        "KW", "TW", "KKW", "KTW", "TKW", "TTW", "SKW", "STW", "KSW", "TSW", "KWW", "TWW", "KWS", "TWS",
        "KWSS", "KWSW", "SKWW", "SKWS", "SKWSS", "SKWSW", "KWSWW", "KWSWS",
    ];

    // The window over a select: every sequence up to three links that holds a Select and a count, then for each of
    // its edges the first sequence of four and of five links that ends with it.
    private static IEnumerable<string> Selected() =>
    [
        "SK", "ST", "KS", "TS", "SSK", "SST", "SKS", "STS", "SKK", "SKT", "STK", "STT", "KSS", "TSS", "KSK", "KST",
        "TSK", "TST", "KKS", "KTS", "TKS", "TTS",
        "KKKS", "SSSK", "SSST", "SSKS", "SSKK", "SSKT",
        "KKKKS", "SSSSK", "SSSST", "SSSKS", "SSSKK", "SSSKT",
    ];

    // Skip and Take over the where states: every such sequence up to three links, then for each further edge of
    // their states the first sequence of four or five links that ends with it.
    private static IEnumerable<string> SkipTaking() =>
    [
        "WK", "WT", "WKK", "WKT", "WKW", "WTK", "WTT", "WTW", "WSK", "WST", "WWK", "WWT",
        "WSKK", "WSKT", "WSKW", "WSTK", "WSTT", "WSTW", "WKWW", "WKWS", "WKWSS", "WKWSW",
        "SWK", "SWT", "KWK", "KWT", "TWK", "TWT", "WKWK", "WKWT", "WTWK", "WTWT", "SWSK", "KWSK", "WKWSK",
        "SWKK", "SWKT", "SWKW", "KWKK", "KWKT", "KWKW", "WKWKK", "WKWKT", "WKWKW",
        "SWSKK", "SWSKT", "SWSKW", "KWSKK", "KWSKT", "KWSKW", "SWKWS", "KWKWS",
        "WKS", "WTS", "WKSS", "WKSK", "WKST", "WKSW", "WSKS", "WKSWK", "WKSWT", "WKSWS", "WKSWW",
        "WWKSS", "WWKSK", "WWKST", "WWKSW",
    ];

    // Every sequence of Skip (K) and Take (T) up to three links, then for each of their edges the first sequence of
    // four and of five links that ends with it (Decision on LINQ-242, item 12).
    private static IEnumerable<string> Windows() =>
        Spelled(Enumerable.Range(1, 3), 'K', 'T').Concat(["KKKK", "KKKT", "KKKKK", "KKKKT"]);

    private static IEnumerable<string> Spelled(IEnumerable<int> lengths, char first, char second) =>
        from length in lengths
        from bits in Enumerable.Range(0, 1 << length)
        select string.Concat(Enumerable.Range(0, length).Select(link => (bits >> link & 1) == 0 ? first : second));

    public static IEnumerable<ReleaseShape> All() => Sequenced().Concat(Wrapped()).Concat(Deep());

    private static IEnumerable<ReleaseShape> Sequenced() =>
        from generic in new[] { false, true }
        from overList in new[] { false, true }
        from terminal in Terminals
        from operators in Sequences()
        where !generic || !OverInt(terminal) || Maps(operators)
        select new ReleaseShape(operators, terminal, overList, generic);

    // Six links are three carriers: a release that passes through two of them, a Skip that reads counts below two.
    private static IEnumerable<ReleaseShape> Deep() =>
        from generic in new[] { false, true }
        from overList in new[] { false, true }
        from terminal in Terminals
        from operators in new[] { "WSWSWS", "STSTSK", "TSKSTK", "WTSTSK", "WWWWWW" }
        where !generic || !OverInt(terminal) || Maps(operators)
        select new ReleaseShape(operators, terminal, overList, generic);

    // Append (A) and Prepend (P) of int items over a closed root: every order up to three links and a mix of five;
    // Concat of an array (C) and of a list (L): every pair, a chain of four, then mixes; then items beside index forms.
    private static IEnumerable<ReleaseShape> Wrapped() =>
        from overList in new[] { false, true }
        from terminal in Terminals
        from operators in Spelled(Enumerable.Range(1, 3), 'A', 'P').Append("APAPP")
            .Concat(Spelled(Enumerable.Range(1, 2), 'C', 'L')).Concat(["CLLC", "AC", "PL", "CA", "LP", "CALP", "PCAPL"])
            .Concat(Added.Where(HoldsAnIndex))
        where terminal is "Count" or "Sum" or "ToList"
            || (HoldsAnIndex(operators) && operators[^1] is not ('A' or 'P'))
        select new ReleaseShape(operators, terminal, overList, false);

    public static IEnumerable<string> Batches() => All().Select(shape => shape.Batch).Distinct();

    public static ReleaseShape[] Batch(string name) => [.. All().Where(shape => shape.Batch == name)];
}
