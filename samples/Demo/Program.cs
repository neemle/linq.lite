using System.Diagnostics;

var startup = GC.GetTotalAllocatedBytes(true);
int[] data = [3, 1, 4, 1, 5, 9, 2, 6, 5, 3, 5];
int[] none = [];
int[] one = [7];
int[] hundred = new int[100];
for (var i = 0; i < hundred.Length; i++) hundred[i] = i;
int limit = 4;
List<int> list = [.. data];
List<int> noneList = [];
List<int> hundredList = [.. hundred];
var step = 0;
Func<int, bool> big = x => x > 2;
Func<int, int> twice = x => x * 2;
string[] words = ["a", "bb", "ccc", "dd", "e"];
List<string> wordList = [.. words];
Func<string, int> len = s => s.Length;
Func<string, bool> longer = s => s.Length > 1;

Scenario[] scenarios =
[
    new("where-select-count", Gate.Zero, () => data.Where(x => x > 2).Select(x => x * 2).Count()),
    new("where-longcount", Gate.Zero, () => data.Where(x => x > 2).LongCount()),
    new("where-select-sum", Gate.Zero, () => data.Where(x => x > 2).Select(x => x * 2).Sum()),
    new("where-where-select-count", Gate.Zero, () => data
        .Where(x => x > 1).Where(x => x < 6).Select(x => x + 1).Count()),
    new("select-select-sum", Gate.Zero, () => data.Select(x => x + 1).Select(x => x * 3).Sum()),
    new("where-select-tolist", Gate.NoMore, Items: () => data.Where(x => x > 2).Select(x => x * 2).ToList()),
    new("where-count", Gate.Zero, () => data.Where(x => x > 2).Count()),
    new("query-where-count", Gate.Zero, () => (from x in data where x > 2 select x).Count()),
    new("query-where-select-count", Gate.Zero, () => (from x in data where x > 2 select x * 2).Count()),
    new("query-where-select-sum", Gate.Zero, () => (from x in data where x > 2 select x * 2).Sum()),
    new("query-list-where-select-count", Gate.Zero, () => (from x in list where x > 2 select x * 2).Count()),
    new("empty-where-count", Gate.Zero, () => none.Where(x => x > 0).Count()),
    new("query-empty-where-count", Gate.Zero, () => (from x in none where x > 0 select x).Count()),
    new("query-where-select-tolist", Gate.NoMore, Items: () => (from x in data where x > 2 select x * 2).ToList()),
    new("closure-cached-where-select-sum", Gate.Info, () => data.Where(x => x > limit).Select(x => x - limit).Sum()),
    new("varying-capture-where-select-sum", Gate.Info, () => { var bound = 2 + (step++ & 1); return data
        .Where(x => x > bound).Select(x => x - bound).Sum(); }),
    new("empty-where-select-count", Gate.Zero, () => none.Where(x => x > 0).Select(x => x).Count()),
    new("empty-where-select-sum", Gate.Zero, () => none.Where(x => x > 0).Select(x => x).Sum()),
    new("empty-where-select-tolist", Gate.NoMore, Items: () => none.Where(x => x > 0).Select(x => x).ToList()),
    new("one-where-select-count", Gate.Zero, () => one.Where(x => x > 2).Select(x => x * 2).Count()),
    new("one-where-select-sum", Gate.Zero, () => one.Where(x => x > 2).Select(x => x * 2).Sum()),
    new("one-where-select-tolist", Gate.NoMore, Items: () => one.Where(x => x > 2).Select(x => x * 2).ToList(),
        Capacity: false),
    new("hundred-where-select-count", Gate.Zero, () => hundred.Where(x => x > 2).Select(x => x * 2).Count()),
    new("hundred-where-select-sum", Gate.Zero, () => hundred.Where(x => x > 2).Select(x => x * 2).Sum()),
    new("hundred-where-select-tolist", Gate.NoMore, Items: () => hundred.Where(x => x > 2).Select(x => x * 2).ToList(),
        Capacity: false),
    new("nothing-passes-count", Gate.Zero, () => data.Where(x => x > 100).Select(x => x).Count()),
    new("list-where-select-count", Gate.Zero, () => list.Where(x => x > 2).Select(x => x * 2).Count()),
    new("list-where-select-sum", Gate.Zero, () => list.Where(x => x > 2).Select(x => x * 2).Sum()),
    new("list-where-where-select-count", Gate.Zero, () => list
        .Where(x => x > 1).Where(x => x < 6).Select(x => x + 1).Count()),
    new("list-select-select-sum", Gate.Zero, () => list.Select(x => x + 1).Select(x => x * 3).Sum()),
    new("list-select-count", Gate.Zero, () => list.Select(x => x * 2).Count()),
    new("list-where-select-tolist", Gate.NoMore, Items: () => list.Where(x => x > 2).Select(x => x * 2).ToList(),
        Capacity: false),
    new("list-select-tolist", Gate.NoMore, Items: () => list.Select(x => x + 1).ToList(), Capacity: false),
    new("empty-list-where-select-sum", Gate.Zero, () => noneList.Where(x => x > 0).Select(x => x).Sum()),
    new("hundred-list-where-select-count", Gate.Zero, () => hundredList.Where(x => x > 2).Select(x => x * 2).Count()),
    new("hundred-list-where-select-sum", Gate.Zero, () => hundredList.Where(x => x > 2).Select(x => x * 2).Sum()),
    new("group-where-select-sum", Gate.Zero, () => data.Where(IsBig).Select(Twice).Sum()),
    new("list-group-where-select-count", Gate.Zero, () => list.Where(IsBig).Select(Twice).Count()),
    new("variable-where-select-count", Gate.Zero, () => data.Where(big).Select(twice).Count()),
    new("list-variable-where-select-sum", Gate.Zero, () => list.Where(big).Select(twice).Sum()),
    new("list-closure-where-select-sum", Gate.Info, () => list.Where(x => x > limit).Select(x => x - limit).Sum()),
    new("select-where-count", Gate.Zero, () => data.Select(x => x * 2).Where(x => x > 6).Count()),
    new("list-select-where-count", Gate.Zero, () => list.Select(x => x * 2).Where(x => x > 6).Count()),
    new("where-select-where-select-sum", Gate.Zero, () => data.Where(Gt1).Select(Twice).Where(Gt6).Select(Inc).Sum()),
    new("list-select-where-select-tolist", Gate.NoMore, Items: () => list.Select(Twice).Where(Gt6).Select(Inc).ToList(),
        Capacity: false),
    new("wsws-sum", Value: () => data.Where(x => x > 1).Select(x => x * 2).Where(x => x > 6).Select(x => x + 1).Sum(),
        Gate: Gate.Zero),
    new("list-sws-tolist", Items: () => list.Select(x => x * 2).Where(x => x > 6).Select(x => x + 1).ToList(),
        Gate: Gate.NoMore, Capacity: false),
    new("where-select-countp", Gate.Zero, () => data.Where(x => x > 2).Select(x => x * 2).Count(x => x > 6)),
    new("where-select-any", Gate.Zero, () => Flag(data.Where(x => x > 2).Select(x => x * 2).Any(x => x > 17))),
    new("where-select-all", Gate.Zero, () => Flag(data.Where(x => x > 2).Select(x => x * 2).All(x => x > 6))),
    new("group-where-select-countp", Gate.Zero, () => data.Where(IsBig).Select(Twice).Count(Gt6)),
    new("group-where-select-any", Gate.Zero, () => Flag(data.Where(IsBig).Select(Twice).Any(Gt6))),
    new("group-where-select-all", Gate.Zero, () => Flag(data.Where(IsBig).Select(Twice).All(Gt1))),
    new("list-where-select-countp", Gate.Zero, () => list.Where(x => x > 2).Select(x => x * 2).Count(x => x > 6)),
    new("list-where-select-any", Gate.Zero, () => Flag(list.Where(x => x > 2).Select(x => x * 2).Any(x => x > 17))),
    new("list-where-select-all", Gate.Zero, () => Flag(list.Where(x => x > 2).Select(x => x * 2).All(x => x > 6))),
    new("list-group-where-select-countp", Gate.Zero, () => list.Where(IsBig).Select(Twice).Count(Gt6)),
    new("list-group-where-select-any", Gate.Zero, () => Flag(list.Where(IsBig).Select(Twice).Any(Gt6))),
    new("list-group-where-select-all", Gate.Zero, () => Flag(list.Where(IsBig).Select(Twice).All(Gt1))),
    new("empty-where-select-any", Gate.Zero, () => Flag(none.Where(x => x > 0).Select(x => x).Any(x => x > 5))),
    new("empty-where-select-all", Gate.Zero, () => Flag(none.Where(x => x > 0).Select(x => x).All(x => x > 5))),
    new("empty-list-select-all", Gate.Zero, () => Flag(noneList.Select(x => x).All(x => x > 5))),
    new("where-select-sum-long", Gate.Zero, () => data.Where(x => x > 2).Select(x => (long)x).Sum()),
    new("generic-select-sum", Gate.Zero, () => { static int S<T>(T[] a, Func<T,int> f) => a
        .Select(f).Sum(); return S(data, twice); }),
    new("generic-string-select-sum", Gate.Zero, () => { static int S<T>(T[] a, Func<T,int> f) => a
        .Select(f).Sum(); return S(words, len); }),
    new("generic-where-select-count", Gate.Zero, () => { static int C<T>(T[] a, Func<T,bool> p, Func<T,T> f) => a
        .Where(p).Select(f).Count(); return C(data, big, twice); }),
    new("generic-list-where-select-sum", Gate.Zero, () => { static int S<T>(
        List<T> a, Func<T,bool> p, Func<T,int> f) => a.Where(p).Select(f).Sum(); return S(list, big, twice); }),
    new("generic-string-where-count", Gate.Zero, () => { static int C<T>(T[] a, Func<T,bool> p) => a
        .Where(p).Count(); return C(words, longer); }),
    new("generic-select-tolist", Gate.NoMore, Items: () => { static List<U> M<T,U>(T[] a, Func<T,U> f) => a
        .Select(f).ToList(); return M(words, len); }, Capacity: false),
    new("generic-where-select-tolist", Gate.NoMore, Items: () => { static List<U> M<T,U>(
        T[] a, Func<T,bool> p, Func<T,U> f) => a.Where(p).Select(f).ToList(); return M(words, longer, len); },
        Capacity: false),
    new("generic-closure-select-sum", Gate.Info, () => { static int S<T>(T[] a, Func<T,int> f) => a
        .Select(f).Sum(); return S(data, x => x + limit); }),
    new("generic-select-select-sum", Gate.Zero, () => { static int S<T>(
        T[] a, Func<T,int> f, Func<int,int> g) => a.Select(f).Select(g).Sum(); return S(data, twice, twice); }),
    new("generic-string-select-select-count", Gate.Zero, () => { static int C<T,U>(
        T[] a, Func<T,U> f, Func<U,int> g) => a.Select(f).Select(g).Count(); return C(words, w => w, len); }),
    new("generic-list-select-select-count", Gate.Zero, () => { static int C<T>(
        List<T> a, Func<T,T> f, Func<T,T> g) => a.Select(f).Select(g).Count(); return C(list, twice, twice); }),
    new("generic-where-select-select-tolist", Gate.NoMore, Items: () => { static List<V> M<T,U,V>(
        T[] a, Func<T,bool> p, Func<T,U> f, Func<U,V> g) => a.Where(p).Select(f).Select(g).ToList();
        return M(words, longer, len, x => x * 10); }, Capacity: false),
    GenericType<int>.SelectSum(data, twice),
    GenericType<string>.WhereCount(words, longer),
    new GenericType<int>(list).WhereSelectSum(big, twice),
    new GenericType<string>(wordList).SelectToList(len),
    GenericConstrained.StructSelectSum(data, twice),
    GenericConstrained.StructWhereSelectToList(list, big, twice),
    GenericConstrained.ComparableWhereCount(hundred),
    GenericConstrained.ComparableSelectSum(words),
    GenericCapturing.SelectToList(words, 10, len),
    GenericCapturing.WhereCount(data, twice),
    GenericCapturing.ListSelectSum(list, 1, twice),
    GenericSelectWhere.SelectWhereCount(data, twice, big),
    GenericSelectWhere.StringSelectWhereCount(words, w => w, longer),
    GenericSelectWhere.StringSelectWhereSum(words, len, x => x > 1),
    GenericSelectWhere.ListSelectWhereToList(list, twice, x => x > 2),
    GenericSelectWhere.StringSelectWhereToList(words, len, x => x > 1),
    GenericTerminals.WhereCount(data, big, x => x > 4),
    GenericTerminals.SelectAny(data, twice, Gt6),
    GenericTerminals.SelectAll(data, twice, Gt6),
    GenericTerminals.WhereSelectCount(data, big, twice, x => x > 6),
    GenericTerminals.WhereSelectAny(data, IsBig, Twice, Gt6),
    GenericTerminals.WhereSelectAll(data, big, twice, x => x > 4),
    GenericTerminals.SelectSelectCount(data, twice, x => x > 6),
    GenericTerminals.SelectSelectAny(data, Twice, Gt6),
    GenericTerminals.SelectSelectAll(data, twice, x => x > 0),
    GenericTerminals.SelectWhereCount(data, twice, big, x => x > 6),
    GenericTerminals.SelectWhereAny(data, Twice, IsBig, Gt6),
    GenericTerminals.SelectWhereAll(data, twice, big, x => x > 6),
    GenericTerminals.ListWhereSelectCount(list, big, twice, x => x > 6),
    GenericTerminals.ListSelectSelectAny(list, Twice, Gt6),
    GenericTerminals.ListSelectWhereAll(list, twice, big, Gt6),
    GenericTerminals.ListWhereAny(list, IsBig, Gt6),
    GenericTerminals.StringWhereSelectCount(words, longer, w => w, w => w.Length > 1),
    GenericSelectChains.Count1Empty(none, Inc),
    GenericSelectChains.Eaod1Empty(none, Inc, x => x),
    GenericSelectChains.Count1One(one, Inc),
    GenericSelectChains.Eaod1One(one, Inc, x => x),
    GenericSelectChains.Count8Empty(none, Inc),
    GenericSelectChains.Eaod8Empty(none, Inc, x => x),
    GenericSelectChains.Count8One(one, Inc),
    GenericSelectChains.Eaod8One(one, Inc, x => x),
    GenericSelectChains.Count64Empty(none, Inc),
    GenericSelectChains.Eaod64Empty(none, Inc, x => x),
    GenericSelectChains.Count64One(one, Inc),
    GenericSelectChains.Eaod64One(one, Inc, x => x),
    GenericSpare.First(one, Inc, args),
    GenericSpare.Last(one, Inc, args),
    new("any-where-select", Gate.Zero, () => Flag(data.Where(x => x > 2).Select(x => x * 2).Any())),
    new("group-any-where-select", Gate.Zero, () => Flag(data.Where(IsBig).Select(Twice).Any())),
    new("any-select", Gate.Zero, () => Flag(data.Select(x => x * 2).Any())),
    new("group-any-select", Gate.Zero, () => Flag(data.Select(Twice).Any())),
    new("any-select-where", Gate.Zero, () => Flag(data.Select(x => x * 2).Where(x => x > 6).Any())),
    new("empty-any-where", Gate.Zero, () => Flag(none.Where(x => x > 0).Any())),
    new("empty-any-select", Gate.Zero, () => Flag(none.Select(x => x).Any())),
    new("nothing-passes-any", Gate.Zero, () => Flag(data.Where(x => x > 100).Select(x => x).Any())),
    new("first-where-select", Gate.Zero, () => data.Where(x => x > 3).Select(x => x * 2).First()),
    new("group-first-where-select", Gate.Zero, () => data.Where(IsBig).Select(Twice).First()),
    new("first-select", Gate.Zero, () => data.Select(x => x * 2).First()),
    new("group-first-select", Gate.Zero, () => data.Select(Twice).First()),
    new("first-select-where", Gate.Zero, () => data.Select(x => x * 2).Where(x => x > 6).First()),
    new("fod-where-select", Gate.Zero, () => data.Where(x => x > 2).Select(x => x * 2).FirstOrDefault()),
    new("group-fod-where-select", Gate.Zero, () => data.Where(IsBig).Select(Twice).FirstOrDefault()),
    new("fod-select", Gate.Zero, () => data.Select(x => x * 2).FirstOrDefault()),
    new("group-fod-select", Gate.Zero, () => data.Select(Twice).FirstOrDefault()),
    new("empty-fod-where", Gate.Zero, () => none.Where(x => x > 0).FirstOrDefault()),
    new("nothing-passes-fod", Gate.Zero, () => data.Where(x => x > 100).Select(x => x).FirstOrDefault()),
    new("list-any-where-select", Gate.Zero, () => Flag(list.Where(x => x > 2).Select(x => x * 2).Any())),
    new("list-group-any-where-select", Gate.Zero, () => Flag(list.Where(IsBig).Select(Twice).Any())),
    new("list-any-select", Gate.Zero, () => Flag(list.Select(x => x * 2).Any())),
    new("list-group-any-select", Gate.Zero, () => Flag(list.Select(Twice).Any())),
    new("list-any-select-where", Gate.Zero, () => Flag(list.Select(x => x * 2).Where(x => x > 6).Any())),
    new("list-empty-any-where", Gate.Zero, () => Flag(noneList.Where(x => x > 0).Any())),
    new("list-empty-any-select", Gate.Zero, () => Flag(noneList.Select(x => x).Any())),
    new("list-nothing-passes-any", Gate.Zero, () => Flag(list.Where(x => x > 100).Select(x => x).Any())),
    new("list-first-where-select", Gate.Zero, () => list.Where(x => x > 3).Select(x => x * 2).First()),
    new("list-group-first-where-select", Gate.Zero, () => list.Where(IsBig).Select(Twice).First()),
    new("list-first-select", Gate.Zero, () => list.Select(x => x * 2).First()),
    new("list-group-first-select", Gate.Zero, () => list.Select(Twice).First()),
    new("list-first-select-where", Gate.Zero, () => list.Select(x => x * 2).Where(x => x > 6).First()),
    new("list-fod-where-select", Gate.Zero, () => list.Where(x => x > 2).Select(x => x * 2).FirstOrDefault()),
    new("list-group-fod-where-select", Gate.Zero, () => list.Where(IsBig).Select(Twice).FirstOrDefault()),
    new("list-fod-select", Gate.Zero, () => list.Select(x => x * 2).FirstOrDefault()),
    new("list-group-fod-select", Gate.Zero, () => list.Select(Twice).FirstOrDefault()),
    new("list-empty-fod-where", Gate.Zero, () => noneList.Where(x => x > 0).FirstOrDefault()),
    new("list-nothing-passes-fod", Gate.Zero, () => list.Where(x => x > 100).Select(x => x).FirstOrDefault()),
    new("last-where-select", Gate.Zero, () => data.Where(x => x > 3).Select(x => x * 2).Last()),
    new("group-last-where-select", Gate.Zero, () => data.Where(IsBig).Select(Twice).Last()),
    new("last-select", Gate.Zero, () => data.Select(x => x * 2).Last()),
    new("last-select-where", Gate.Zero, () => data.Select(x => x * 2).Where(x => x > 6).Last()),
    new("lod-where-select", Gate.Zero, () => data.Where(x => x > 2).Select(x => x * 2).LastOrDefault()),
    new("group-lod-where-select", Gate.Zero, () => data.Where(IsBig).Select(Twice).LastOrDefault()),
    new("empty-lod-where", Gate.Zero, () => none.Where(x => x > 0).LastOrDefault()),
    new("list-last-where-select", Gate.Zero, () => list.Where(x => x > 3).Select(x => x * 2).Last()),
    new("list-group-last-where-select", Gate.Zero, () => list.Where(IsBig).Select(Twice).Last()),
    new("list-last-select-where", Gate.Zero, () => list.Select(x => x * 2).Where(x => x > 6).Last()),
    new("list-lod-where-select", Gate.Zero, () => list.Where(x => x > 2).Select(x => x * 2).LastOrDefault()),
    new("list-group-lod-where-select", Gate.Zero, () => list.Where(IsBig).Select(Twice).LastOrDefault()),
    GenericTerminals.AnyWhere(data, big),
    GenericTerminals.AnySelect(data, twice),
    GenericTerminals.AnyWhereSelect(data, big, twice),
    GenericTerminals.AnySelectSelect(data, twice),
    GenericTerminals.AnySelectWhere(data, twice, big),
    GenericTerminals.NothingPassesAny(words, w => w.Length > 9),
    GenericTerminals.ListAnySelect(list, twice),
    GenericTerminals.ListAnySelectSelect(list, twice),
    GenericTerminals.ListAnyWhere(list, big),
    GenericTerminals.FirstWhere(words, longer),
    GenericTerminals.FirstSelect(words, len),
    GenericTerminals.FirstWhereSelect(words, longer, len),
    GenericTerminals.FirstSelectSelect(words, w => w, len),
    GenericTerminals.FirstSelectWhere(data, twice, big),
    GenericTerminals.ListFirstWhereSelect(wordList, longer, len),
    GenericTerminals.ListFirstSelectSelect(wordList, w => w, len),
    GenericTerminals.ListFirstSelectWhere(list, twice, big),
    GenericTerminals.FirstOrDefaultWhere(words, longer),
    GenericTerminals.NothingPassesFirstOrDefault(words, w => w.Length > 9),
    GenericTerminals.FirstOrDefaultSelect(words, len),
    GenericTerminals.FirstOrDefaultWhereSelect(words, longer, len),
    GenericTerminals.FirstOrDefaultSelectSelect(words, w => w, len),
    GenericTerminals.FirstOrDefaultSelectWhere(data, twice, big),
    GenericTerminals.ListFirstOrDefaultWhere(wordList, longer),
    GenericTerminals.ListFirstOrDefaultSelectSelect(wordList, w => w, len),
    GenericTerminals.LastWhereSelect(words, longer, len),
    GenericTerminals.LastSelectWhereSelect(data, twice, big, x => x + 1),
    GenericTerminals.ListLastSelectWhere(list, twice, big),
    GenericTerminals.LastOrDefaultWhere(words, longer),
    GenericTerminals.ListLastOrDefaultSelectSelect(wordList, w => w, len),
    new("firstp-where", Gate.Zero, () => data.Where(x => x > 2).First(x => x > 4)),
    new("group-firstp-where", Gate.Zero, () => data.Where(IsBig).First(Gt6)),
    new("fodp-where", Gate.Zero, () => data.Where(x => x > 2).FirstOrDefault(x => x > 4)),
    new("group-fodp-where", Gate.Zero, () => data.Where(IsBig).FirstOrDefault(Gt6)),
    new("lastp-where", Gate.Zero, () => data.Where(x => x > 2).Last(x => x > 4)),
    new("group-lastp-where", Gate.Zero, () => data.Where(IsBig).Last(Gt6)),
    new("lodp-where", Gate.Zero, () => data.Where(x => x > 2).LastOrDefault(x => x > 4)),
    new("group-lodp-where", Gate.Zero, () => data.Where(IsBig).LastOrDefault(Gt6)),
    new("single-where", Gate.Zero, () => data.Where(x => x > 8).Single()),
    new("group-single-where", Gate.Zero, () => data.Where(Gt8).Single()),
    new("sod-where", Gate.Zero, () => data.Where(x => x > 8).SingleOrDefault()),
    new("group-sod-where", Gate.Zero, () => data.Where(Gt8).SingleOrDefault()),
    new("singlep-where", Gate.Zero, () => data.Where(x => x > 2).Single(x => x > 8)),
    new("group-singlep-where", Gate.Zero, () => data.Where(IsBig).Single(Gt8)),
    new("sodp-where", Gate.Zero, () => data.Where(x => x > 2).SingleOrDefault(x => x > 8)),
    new("group-sodp-where", Gate.Zero, () => data.Where(IsBig).SingleOrDefault(Gt8)),
    new("list-firstp-where", Gate.Zero, () => list.Where(x => x > 2).First(x => x > 4)),
    new("list-group-firstp-where", Gate.Zero, () => list.Where(IsBig).First(Gt6)),
    new("list-fodp-where", Gate.Zero, () => list.Where(x => x > 2).FirstOrDefault(x => x > 4)),
    new("list-group-fodp-where", Gate.Zero, () => list.Where(IsBig).FirstOrDefault(Gt6)),
    new("list-lastp-where", Gate.Zero, () => list.Where(x => x > 2).Last(x => x > 4)),
    new("list-group-lastp-where", Gate.Zero, () => list.Where(IsBig).Last(Gt6)),
    new("list-lodp-where", Gate.Zero, () => list.Where(x => x > 2).LastOrDefault(x => x > 4)),
    new("list-group-lodp-where", Gate.Zero, () => list.Where(IsBig).LastOrDefault(Gt6)),
    new("list-single-where", Gate.Zero, () => list.Where(x => x > 8).Single()),
    new("list-group-single-where", Gate.Zero, () => list.Where(Gt8).Single()),
    new("list-sod-where", Gate.Zero, () => list.Where(x => x > 8).SingleOrDefault()),
    new("list-group-sod-where", Gate.Zero, () => list.Where(Gt8).SingleOrDefault()),
    new("list-singlep-where", Gate.Zero, () => list.Where(x => x > 2).Single(x => x > 8)),
    new("list-group-singlep-where", Gate.Zero, () => list.Where(IsBig).Single(Gt8)),
    new("list-sodp-where", Gate.Zero, () => list.Where(x => x > 2).SingleOrDefault(x => x > 8)),
    new("list-group-sodp-where", Gate.Zero, () => list.Where(IsBig).SingleOrDefault(Gt8)),
    GenericMatches.FirstpWhere(data, big, x => x > 4),
    GenericMatches.FirstpSelect(data, twice, x => x > 6),
    GenericMatches.FirstpPushed(data, twice, big, x => x > 6),
    GenericMatches.FodpWhere(data, big, x => x > 4),
    GenericMatches.FodpSelect(data, twice, x => x > 6),
    GenericMatches.FodpPushed(data, twice, big, x => x > 6),
    GenericMatches.LastpWhere(data, big, x => x > 4),
    GenericMatches.LastpSelect(data, twice, x => x > 6),
    GenericMatches.LastpPushed(data, twice, big, x => x > 6),
    GenericMatches.LodpWhere(data, big, x => x > 4),
    GenericMatches.LodpSelect(data, twice, x => x > 6),
    GenericMatches.LodpPushed(data, twice, big, x => x > 6),
    GenericMatches.SingleWhere(data, x => x > 8),
    GenericMatches.SingleSelect(one, twice),
    GenericMatches.SinglePushed(data, twice, x => x > 16),
    GenericMatches.SodWhere(data, x => x > 8),
    GenericMatches.SodSelect(one, twice),
    GenericMatches.SodPushed(data, twice, x => x > 16),
    GenericMatches.SinglepWhere(data, big, x => x > 8),
    GenericMatches.SinglepSelect(data, twice, x => x > 16),
    GenericMatches.SinglepPushed(data, twice, big, x => x > 16),
    GenericMatches.SodpWhere(data, big, x => x > 8),
    GenericMatches.SodpSelect(data, twice, x => x > 16),
    GenericMatches.SodpPushed(data, twice, big, x => x > 16),
    new("elementat-where", Gate.Zero, () => data.Where(x => x > 2).ElementAt(3)),
    new("group-elementat-where", Gate.Zero, () => data.Where(IsBig).ElementAt(3)),
    new("elementat-select", Gate.Zero, () => data.Select(x => x * 2).ElementAt(4)),
    new("group-elementat-select", Gate.Zero, () => data.Select(Twice).ElementAt(4)),
    new("elementat-where-select", Gate.Zero, () => data.Where(x => x > 2).Select(x => x * 2).ElementAt(2)),
    new("group-elementat-where-select", Gate.Zero, () => data.Where(IsBig).Select(Twice).ElementAt(2)),
    new("elementat-select-where", Gate.Zero, () => data.Select(x => x * 2).Where(x => x > 6).ElementAt(2)),
    new("group-elementat-select-where", Gate.Zero, () => data.Select(Twice).Where(Gt6).ElementAt(2)),
    new("eaod-where", Gate.Zero, () => data.Where(x => x > 2).ElementAtOrDefault(20)),
    new("group-eaod-where", Gate.Zero, () => data.Where(IsBig).ElementAtOrDefault(20)),
    new("eaod-select", Gate.Zero, () => data.Select(x => x * 2).ElementAtOrDefault(1)),
    new("group-eaod-select", Gate.Zero, () => data.Select(Twice).ElementAtOrDefault(1)),
    new("eaod-where-select", Gate.Zero, () => data.Where(x => x > 2).Select(x => x * 2).ElementAtOrDefault(7)),
    new("group-eaod-where-select", Gate.Zero, () => data.Where(IsBig).Select(Twice).ElementAtOrDefault(7)),
    new("eaod-select-where", Gate.Zero, () => data.Select(x => x * 2).Where(x => x > 6).ElementAtOrDefault(9)),
    new("group-eaod-select-where", Gate.Zero, () => data.Select(Twice).Where(Gt6).ElementAtOrDefault(9)),
    new("contains-where", Gate.Zero, () => Flag(data.Where(x => x > 2).Contains(9))),
    new("group-contains-where", Gate.Zero, () => Flag(data.Where(IsBig).Contains(9))),
    new("contains-select", Gate.Zero, () => Flag(data.Select(x => x * 2).Contains(7))),
    new("group-contains-select", Gate.Zero, () => Flag(data.Select(Twice).Contains(7))),
    new("contains-where-select", Gate.Zero, () => Flag(data.Where(x => x > 2).Select(x => x * 2).Contains(18))),
    new("group-contains-where-select", Gate.Zero, () => Flag(data.Where(IsBig).Select(Twice).Contains(18))),
    new("contains-select-where", Gate.Zero, () => Flag(data.Select(x => x * 2).Where(x => x > 6).Contains(6))),
    new("group-contains-select-where", Gate.Zero, () => Flag(data.Select(Twice).Where(Gt6).Contains(6))),
    new("list-elementat-where", Gate.Zero, () => list.Where(x => x > 2).ElementAt(3)),
    new("list-group-elementat-where", Gate.Zero, () => list.Where(IsBig).ElementAt(3)),
    new("list-elementat-select", Gate.Zero, () => list.Select(x => x * 2).ElementAt(4)),
    new("list-group-elementat-select", Gate.Zero, () => list.Select(Twice).ElementAt(4)),
    new("list-elementat-where-select", Gate.Zero, () => list.Where(x => x > 2).Select(x => x * 2).ElementAt(2)),
    new("list-group-elementat-where-select", Gate.Zero, () => list.Where(IsBig).Select(Twice).ElementAt(2)),
    new("list-elementat-select-where", Gate.Zero, () => list.Select(x => x * 2).Where(x => x > 6).ElementAt(2)),
    new("list-group-elementat-select-where", Gate.Zero, () => list.Select(Twice).Where(Gt6).ElementAt(2)),
    new("list-eaod-where", Gate.Zero, () => list.Where(x => x > 2).ElementAtOrDefault(20)),
    new("list-group-eaod-where", Gate.Zero, () => list.Where(IsBig).ElementAtOrDefault(20)),
    new("list-eaod-select", Gate.Zero, () => list.Select(x => x * 2).ElementAtOrDefault(1)),
    new("list-group-eaod-select", Gate.Zero, () => list.Select(Twice).ElementAtOrDefault(1)),
    new("list-eaod-where-select", Gate.Zero, () => list.Where(x => x > 2).Select(x => x * 2).ElementAtOrDefault(7)),
    new("list-group-eaod-where-select", Gate.Zero, () => list.Where(IsBig).Select(Twice).ElementAtOrDefault(7)),
    new("list-eaod-select-where", Gate.Zero, () => list.Select(x => x * 2).Where(x => x > 6).ElementAtOrDefault(9)),
    new("list-group-eaod-select-where", Gate.Zero, () => list.Select(Twice).Where(Gt6).ElementAtOrDefault(9)),
    new("list-contains-where", Gate.Zero, () => Flag(list.Where(x => x > 2).Contains(9))),
    new("list-group-contains-where", Gate.Zero, () => Flag(list.Where(IsBig).Contains(9))),
    new("list-contains-select", Gate.Zero, () => Flag(list.Select(x => x * 2).Contains(7))),
    new("list-group-contains-select", Gate.Zero, () => Flag(list.Select(Twice).Contains(7))),
    new("list-contains-where-select", Gate.Zero, () => Flag(list.Where(x => x > 2).Select(x => x * 2).Contains(18))),
    new("list-group-contains-where-select", Gate.Zero, () => Flag(list.Where(IsBig).Select(Twice).Contains(18))),
    new("list-contains-select-where", Gate.Zero, () => Flag(list.Select(x => x * 2).Where(x => x > 6).Contains(6))),
    new("list-group-contains-select-where", Gate.Zero, () => Flag(list.Select(Twice).Where(Gt6).Contains(6))),
    GenericElements.ElementAtWhere(data, big, 3),
    GenericElements.ElementAtSelect(data, twice, 4),
    GenericElements.ElementAtWhereSelect(data, big, twice, 2),
    GenericElements.ElementAtSelectWhere(data, twice, x => x > 6, 2),
    GenericElements.ElementAtSelectSelect(data, twice, 5),
    GenericElements.EaodWhere(data, big, 20),
    GenericElements.EaodSelect(data, twice, 1),
    GenericElements.EaodWhereSelect(data, big, twice, 7),
    GenericElements.EaodSelectWhere(data, twice, x => x > 6, 9),
    GenericElements.EaodSelectSelect(data, twice, 5),
    GenericElements.ContainsWhere(data, big, 9),
    GenericElements.ContainsSelect(data, twice, 7),
    GenericElements.ContainsWhereSelect(data, big, twice, 18),
    GenericElements.ContainsSelectWhere(data, twice, x => x > 6, 6),
    GenericElements.ContainsSelectSelect(data, twice, 36),
    GenericElements.ListElementAtWhere(list, big, 3),
    GenericElements.ListElementAtSelect(list, twice, 4),
    GenericElements.ListEaodSelectWhere(list, twice, x => x > 6, 2),
    GenericElements.ListContainsWhere(list, big, 9),
    GenericElements.ListContainsSelectSelect(list, twice, 36),
    new("toarray-select", Gate.NoMore, Elements: () => data.Select(x => x + 1).ToArray()),
    new("toarray-where", Gate.NoMore, Elements: () => data.Where(x => x > 2).ToArray()),
    new("toarray-where-select", Gate.NoMore, Elements: () => data.Where(x => x > 2).Select(x => x * 2).ToArray()),
    new("toarray-select-where", Gate.NoMore, Elements: () => data.Select(x => x * 2).Where(x => x > 6).ToArray()),
    new("toarray-group-select", Gate.NoMore, Elements: () => data.Select(Twice).ToArray()),
    new("toarray-group-where-select", Gate.NoMore, Elements: () => data.Where(IsBig).Select(Twice).ToArray()),
    new("toarray-group-sws", Gate.NoMore, Elements: () => data.Select(Twice).Where(Gt6).Select(Inc).ToArray()),
    new("toarray-4", Gate.NoMore, Elements: () => data.Select(Twice).Where(Gt6).Select(Inc).Where(Gt8).ToArray()),
    new("list-toarray-select", Gate.NoMore, Elements: () => list.Select(x => x + 1).ToArray()),
    new("list-toarray-where", Gate.NoMore, Elements: () => list.Where(x => x > 2).ToArray()),
    new("list-toarray-where-select", Gate.NoMore, Elements: () => list.Where(x => x > 2).Select(x => x * 2).ToArray()),
    new("list-toarray-select-where", Gate.NoMore, Elements: () => list.Select(x => x * 2).Where(x => x > 6).ToArray()),
    new("list-toarray-group-select", Gate.NoMore, Elements: () => list.Select(Twice).ToArray()),
    new("list-toarray-group-where-select", Gate.NoMore, Elements: () => list.Where(IsBig).Select(Twice).ToArray()),
    new("empty-toarray-select", Gate.NoMore, Elements: () => none.Select(x => x + 1).ToArray()),
    new("empty-toarray-where", Gate.NoMore, Elements: () => none.Where(x => x > 0).ToArray()),
    new("empty-toarray-where-select", Gate.NoMore, Elements: () => none.Where(x => x > 0).Select(Same).ToArray()),
    new("empty-toarray-group-where-select", Gate.NoMore, Elements: () => none.Where(IsBig).Select(Twice).ToArray()),
    new("empty-toarray-4", Gate.NoMore, Elements: () => none.Select(Twice).Where(Gt6).Select(Inc).Where(Gt8).ToArray()),
    new("list-empty-toarray-ws", Gate.NoMore, Elements: () => noneList.Where(x => x > 0).Select(Same).ToArray()),
    new("one-toarray-where-select", Gate.NoMore, Elements: () => one.Where(x => x > 2).Select(x => x * 2).ToArray()),
    new("hundred-toarray-select", Gate.NoMore, Elements: () => hundred.Select(x => x * 2).ToArray()),
    new("hundred-toarray-ws", Gate.NoMore, Elements: () => hundred.Where(x => x > 2).Select(x => x * 2).ToArray()),
    new("hundred-list-toarray-select", Gate.NoMore, Elements: () => hundredList.Select(x => x * 2).ToArray()),
    new("hundred-list-toarray", Gate.NoMore, Elements: () => hundredList.Where(IsBig).Select(Twice).ToArray()),
    new("nothing-passes-toarray", Gate.NoMore, Elements: () => data.Where(x => x > 100).Select(Same).ToArray()),
    GenericArrays.SelectToArray(data, twice),
    GenericArrays.WhereToArray(data, big),
    GenericArrays.WhereSelectToArray(data, big, twice),
    GenericArrays.SelectWhereToArray(data, twice, big),
    GenericArrays.SelectSelectToArray(data, twice),
    GenericArrays.WhereSelectSelectToArray(data, big, twice),
    GenericArrays.SelectWhereSelectWhereToArray(data, twice, big),
    GenericArrays.StringSelectToArray(words, len),
    GenericArrays.StringWhereSelectToArray(words, longer, len),
    GenericArrays.ListSelectToArray(list, twice),
    GenericArrays.ListWhereToArray(list, big),
    GenericArrays.ListWhereSelectToArray(list, big, twice),
    GenericArrays.EmptySelectToArray(none, twice),
    GenericArrays.EmptyWhereToArray(none, big),
    GenericArrays.EmptySelectWhereToArray(none, twice, big),
    GenericArrays.EmptySelectSelectToArray(none, twice),
    GenericArrays.EmptyWhereSelectSelectToArray(none, big, twice),
    GenericArrays.EmptyListWhereSelectToArray(noneList, big, twice),
    new("min-where-select", Gate.Zero, () => data.Where(x => x > 2).Select(x => x * 2).Min()),
    new("group-min-where-select", Gate.Zero, () => data.Where(IsBig).Select(Twice).Min()),
    new("list-min-where-select", Gate.Zero, () => list.Where(x => x > 2).Select(x => x * 2).Min()),
    new("list-group-min-where-select", Gate.Zero, () => list.Where(IsBig).Select(Twice).Min()),
    new("max-where-select", Gate.Zero, () => data.Where(x => x > 2).Select(x => x * 2).Max()),
    new("group-max-where-select", Gate.Zero, () => data.Where(IsBig).Select(Twice).Max()),
    new("list-max-where-select", Gate.Zero, () => list.Where(x => x > 2).Select(x => x * 2).Max()),
    new("list-group-max-where-select", Gate.Zero, () => list.Where(IsBig).Select(Twice).Max()),
    GenericExtremes.MinS(data, twice),
    GenericExtremes.MinSS(data, twice, twice),
    GenericExtremes.MinSW(data, twice, big),
    GenericExtremes.MinSSS(data, twice, twice, twice),
    GenericExtremes.MinSSW(data, twice, twice, big),
    GenericExtremes.MinSWS(data, twice, big, twice),
    GenericExtremes.MinSWW(data, twice, big, big),
    GenericExtremes.MinSSSS(data, twice, twice, twice, twice),
    GenericExtremes.MinSSSW(data, twice, twice, twice, big),
    GenericExtremes.MinSSWS(data, twice, twice, big, twice),
    GenericExtremes.MinSSWW(data, twice, twice, big, big),
    GenericExtremes.MinSWSS(data, twice, big, twice, twice),
    GenericExtremes.MinSWSW(data, twice, big, twice, big),
    GenericExtremes.MinSWWS(data, twice, big, big, twice),
    GenericExtremes.MinSWWW(data, twice, big, big, big),
    GenericExtremes.MinWS(data, big, twice),
    GenericExtremes.MinWSS(data, big, twice, twice),
    GenericExtremes.MinWSW(data, big, twice, big),
    GenericExtremes.MinWSSS(data, big, twice, twice, twice),
    GenericExtremes.MinWSSW(data, big, twice, twice, big),
    GenericExtremes.MinWSWS(data, big, twice, big, twice),
    GenericExtremes.MinWSWW(data, big, twice, big, big),
    GenericExtremes.ListMinS(list, twice),
    GenericExtremes.ListMinSS(list, twice, twice),
    GenericExtremes.ListMinSW(list, twice, big),
    GenericExtremes.ListMinSSS(list, twice, twice, twice),
    GenericExtremes.ListMinSSW(list, twice, twice, big),
    GenericExtremes.ListMinSWS(list, twice, big, twice),
    GenericExtremes.ListMinSWW(list, twice, big, big),
    GenericExtremes.ListMinSSSS(list, twice, twice, twice, twice),
    GenericExtremes.ListMinSSSW(list, twice, twice, twice, big),
    GenericExtremes.ListMinSSWS(list, twice, twice, big, twice),
    GenericExtremes.ListMinSSWW(list, twice, twice, big, big),
    GenericExtremes.ListMinSWSS(list, twice, big, twice, twice),
    GenericExtremes.ListMinSWSW(list, twice, big, twice, big),
    GenericExtremes.ListMinSWWS(list, twice, big, big, twice),
    GenericExtremes.ListMinSWWW(list, twice, big, big, big),
    GenericExtremes.ListMinWS(list, big, twice),
    GenericExtremes.ListMinWSS(list, big, twice, twice),
    GenericExtremes.ListMinWSW(list, big, twice, big),
    GenericExtremes.ListMinWSSS(list, big, twice, twice, twice),
    GenericExtremes.ListMinWSSW(list, big, twice, twice, big),
    GenericExtremes.ListMinWSWS(list, big, twice, big, twice),
    GenericExtremes.ListMinWSWW(list, big, twice, big, big),
    GenericExtremes.MaxS(data, twice),
    GenericExtremes.MaxSS(data, twice, twice),
    GenericExtremes.MaxSW(data, twice, big),
    GenericExtremes.MaxSSS(data, twice, twice, twice),
    GenericExtremes.MaxSSW(data, twice, twice, big),
    GenericExtremes.MaxSWS(data, twice, big, twice),
    GenericExtremes.MaxSWW(data, twice, big, big),
    GenericExtremes.MaxSSSS(data, twice, twice, twice, twice),
    GenericExtremes.MaxSSSW(data, twice, twice, twice, big),
    GenericExtremes.MaxSSWS(data, twice, twice, big, twice),
    GenericExtremes.MaxSSWW(data, twice, twice, big, big),
    GenericExtremes.MaxSWSS(data, twice, big, twice, twice),
    GenericExtremes.MaxSWSW(data, twice, big, twice, big),
    GenericExtremes.MaxSWWS(data, twice, big, big, twice),
    GenericExtremes.MaxSWWW(data, twice, big, big, big),
    GenericExtremes.MaxWS(data, big, twice),
    GenericExtremes.MaxWSS(data, big, twice, twice),
    GenericExtremes.MaxWSW(data, big, twice, big),
    GenericExtremes.MaxWSSS(data, big, twice, twice, twice),
    GenericExtremes.MaxWSSW(data, big, twice, twice, big),
    GenericExtremes.MaxWSWS(data, big, twice, big, twice),
    GenericExtremes.MaxWSWW(data, big, twice, big, big),
    GenericExtremes.ListMaxS(list, twice),
    GenericExtremes.ListMaxSS(list, twice, twice),
    GenericExtremes.ListMaxSW(list, twice, big),
    GenericExtremes.ListMaxSSS(list, twice, twice, twice),
    GenericExtremes.ListMaxSSW(list, twice, twice, big),
    GenericExtremes.ListMaxSWS(list, twice, big, twice),
    GenericExtremes.ListMaxSWW(list, twice, big, big),
    GenericExtremes.ListMaxSSSS(list, twice, twice, twice, twice),
    GenericExtremes.ListMaxSSSW(list, twice, twice, twice, big),
    GenericExtremes.ListMaxSSWS(list, twice, twice, big, twice),
    GenericExtremes.ListMaxSSWW(list, twice, twice, big, big),
    GenericExtremes.ListMaxSWSS(list, twice, big, twice, twice),
    GenericExtremes.ListMaxSWSW(list, twice, big, twice, big),
    GenericExtremes.ListMaxSWWS(list, twice, big, big, twice),
    GenericExtremes.ListMaxSWWW(list, twice, big, big, big),
    GenericExtremes.ListMaxWS(list, big, twice),
    GenericExtremes.ListMaxWSS(list, big, twice, twice),
    GenericExtremes.ListMaxWSW(list, big, twice, big),
    GenericExtremes.ListMaxWSSS(list, big, twice, twice, twice),
    GenericExtremes.ListMaxWSSW(list, big, twice, twice, big),
    GenericExtremes.ListMaxWSWS(list, big, twice, big, twice),
    GenericExtremes.ListMaxWSWW(list, big, twice, big, big),
    new("aggregate-where-select", Gate.Zero, () => data.Where(x => x > 2).Select(x => x * 2)
        .Aggregate((t, x) => t * 31 + x)),
    new("aggregate-seed-where-select", Gate.Zero, () => data.Where(x => x > 2).Select(x => x * 2)
        .Aggregate(100, (t, x) => t * 31 + x)),
    new("aggregate-selector-where-select", Gate.Zero, () => data.Where(x => x > 2).Select(x => x * 2)
        .Aggregate(100, (t, x) => t * 31 + x, t => t + 1)),
    new("group-aggregate-where-select", Gate.Zero, () => data.Where(IsBig).Select(Twice).Aggregate(Fold)),
    new("group-aggregate-seed-where-select", Gate.Zero, () => data.Where(IsBig).Select(Twice).Aggregate(100, Fold)),
    new("group-aggregate-selector-where-select", Gate.Zero, () => data.Where(IsBig).Select(Twice)
        .Aggregate(100, Fold, Inc)),
    new("list-aggregate-where-select", Gate.Zero, () => list.Where(x => x > 2).Select(x => x * 2)
        .Aggregate((t, x) => t * 31 + x)),
    new("list-aggregate-seed-where-select", Gate.Zero, () => list.Where(x => x > 2).Select(x => x * 2)
        .Aggregate(100, (t, x) => t * 31 + x)),
    new("list-aggregate-selector-where-select", Gate.Zero, () => list.Where(x => x > 2).Select(x => x * 2)
        .Aggregate(100, (t, x) => t * 31 + x, t => t + 1)),
    new("list-group-aggregate-where-select", Gate.Zero, () => list.Where(IsBig).Select(Twice).Aggregate(Fold)),
    new("list-group-aggregate-seed-where-select", Gate.Zero, () => list.Where(IsBig).Select(Twice)
        .Aggregate(100, Fold)),
    new("list-group-aggregate-selector-where-select", Gate.Zero, () => list.Where(IsBig).Select(Twice)
        .Aggregate(100, Fold, Inc)),
    GenericAggregates.FoldWhere(data, big, Fold),
    GenericAggregates.SeedWhere(data, big, Fold),
    GenericAggregates.SelectorWhere(data, big, Fold, Inc),
    GenericAggregates.FoldSelect(data, twice, Fold),
    GenericAggregates.SeedSelect(data, twice, Fold),
    GenericAggregates.SelectorSelect(data, twice, Fold, Inc),
    GenericAggregates.FoldWhereSelect(data, big, twice, Fold),
    GenericAggregates.SeedWhereSelect(data, big, twice, Fold),
    GenericAggregates.SelectorWhereSelect(data, big, twice, Fold, Inc),
    GenericAggregates.FoldSelectWhere(data, twice, big, Fold),
    GenericAggregates.SeedSelectWhere(data, twice, big, Fold),
    GenericAggregates.SelectorSelectWhere(data, twice, big, Fold, Inc),
    GenericAggregates.FoldSelectSelect(data, twice, Twice, Fold),
    GenericAggregates.SeedSelectSelect(data, twice, Twice, Fold),
    GenericAggregates.SelectorSelectSelect(data, twice, Twice, Fold, Inc),
    GenericAggregates.ListFoldWhere(list, big, Fold),
    GenericAggregates.ListSeedWhere(list, big, Fold),
    GenericAggregates.ListSelectorWhere(list, big, Fold, Inc),
    GenericAggregates.ListFoldSelect(list, twice, Fold),
    GenericAggregates.ListSeedSelect(list, twice, Fold),
    GenericAggregates.ListSelectorSelect(list, twice, Fold, Inc),
    GenericAggregates.OpenSelect(data, twice, Fold, 100),
    .. SourceLengthRows.All(),
    .. Windows.All(data, list, hundred, hundredList),
    .. SelectWindows.All(data, list, hundred, hundredList),
    .. FilteredWindows.All(data, list, hundred, hundredList),
    .. SkipTakeWhere.All(data, list, hundred, hundredList),
    .. Wrappers.All(data, list, hundred, hundredList, words),
    .. IndexChains.All(data, list, hundred, hundredList, noneList),
    .. Ranges.All(data, list, hundred, hundredList),
    .. Concats.All(data, list, hundred, hundredList, words),
    .. Mixes.All(data, list, [8, 9], [8, 9]),
    .. WrappedIterators.All(data, list, big, twice),
    .. StagesAfterWrappers.All(data, list, big, twice),
    .. WrapperEnds.All(data, list, big, twice),
    .. WrapperPlaces.All(data, list, big, twice),
    .. WrapperArrays.All(data, list, big, twice),
    .. WrapperScans.All(data, list, big, twice),
    .. WrapperMatches.All(data, list, big, twice),
    .. GenericIndexChains.All(data, list, words),
    .. EmptyIndexChains.All(none),
    .. CarriedChains.All(data, list, words),
    .. FiledChains.All(data),
    .. BuiltCollections.All(data, list, hundred, hundredList),
    .. Generators.All(),
    .. GenericGenerators.All(),
    .. LaterChains.All(data, list, hundred, hundredList, words),
    .. CriteriaRows.All(data, list, [.. data]),
    .. CollectionRoots.All(data),
    .. ElementShapes.All(data, list, words),
    .. ThrowingChains.All(data),
    .. PointerChains.All(),
    .. KeptSizes.All(hundred),
];

if (args.Length == 3 && args[0] == "--repeat") return Repeat(scenarios, args[1], args[2]);

if (args is ["--time"]) return Timing.Serve(scenarios);

if (args.Length > 1 || (args.Length == 1 && args[0] != "--measure"))
{
    Console.Error.WriteLine("usage: Demo [--measure | --time | --repeat <scenario> <count>]");
    return 2;
}

ReportAll(scenarios);

if (args.Length == 1) Measure(scenarios, startup);
return 0;

static void ReportAll(Scenario[] all)
{
    foreach (var s in all)
    {
        if (s.Items is { } items) ReportList(s.Name, items(), s.Capacity);
        else if (s.Elements is { } elements) ReportArray(s.Name, elements());
        else Report(s.Name, s.Value!());
    }
}

static int Flag(bool value) => value ? 1 : 0;

static bool IsBig(int x) => x > 2;

static int Twice(int x) => x * 2;

static bool Gt1(int x) => x > 1;

static bool Gt6(int x) => x > 6;

static bool Gt8(int x) => x > 8;

static int Inc(int x) => x + 1;

static int Same(int x) => x;

static int Fold(int t, int x) => t * 31 + x;

static void Report(string name, long value) => Console.WriteLine($"{name}: {value}");

static void ReportList(string name, List<int> values, bool capacity) => Console.WriteLine(
    $"{name}: [{string.Join(",", values)}] count {values.Count}{(capacity ? $" capacity {values.Capacity}" : "")}");

static void ReportArray(string name, Array values)
{
    var text = new System.Text.StringBuilder();
    foreach (var value in values) text.Append(text.Length == 0 ? "" : ",").Append(value);
    Console.WriteLine($"{name}: [{text}] {values.GetType().Name} length {values.Length}");
}

static long Call(Scenario s) =>
    s.Items is { } items ? items().Count : s.Elements is { } elements ? elements().Length : s.Value!();

static int Repeat(Scenario[] scenarios, string name, string count)
{
    Scenario? found = null;
    foreach (var s in scenarios) if (s.Name == name) found = s;
    if (found is null || !long.TryParse(count, out var calls) || calls < 0)
    {
        Console.Error.WriteLine($"unknown scenario or bad count: {name} {count}");
        return 2;
    }
    long sink = 0;
    for (var i = 0L; i < calls; i++) sink += Call(found);
    Console.WriteLine($"{found.Name} {found.Gate.ToString().ToLowerInvariant()} {sink}");
    return 0;
}

static void Measure(Scenario[] scenarios, long startup)
{
    long sink = 0;
    var concurrent = GC.GetConfigurationVariables().GetValueOrDefault("ConcurrentGC", "unknown");
    Console.Error.WriteLine($"gcmode concurrent={concurrent} server={System.Runtime.GCSettings.IsServerGC}");
    var compact = AppContext.TryGetSwitch("System.Linq.Enumerable.IsSizeOptimized", out var on) && on;
    Console.Error.WriteLine($"context System.Linq.Enumerable.IsSizeOptimized={compact}");
    Console.Error.WriteLine($"context startup-allocated={startup}");
    foreach (var s in scenarios)
    {
        for (var i = 0; i < 200; i++) sink += Call(s);
        var worst = Window(s, ref sink);
        Console.Error.WriteLine($"{s.Name} {worst} {s.Gate.ToString().ToLowerInvariant()}");
    }
    GC.KeepAlive(sink);
}

// One strict window of 3000 single calls: the worst call is the figure. A worst above 0 also prints one context line
// of counters, whose prefix is no scenario name, so a call that allocated can be told from a skewed counter.
static long Window(Scenario s, ref long sink)
{
    long worst = 0, worstAt = 0;
    var collections = $"{GC.CollectionCount(0)}/{GC.CollectionCount(1)}/{GC.CollectionCount(2)}";
    var allocated = GC.GetTotalAllocatedBytes(false);
    var begin = Stopwatch.GetTimestamp();
    for (var i = 0; i < 3000; i++)
    {
        var before = GC.GetAllocatedBytesForCurrentThread();
        sink += Call(s);
        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        if (bytes <= worst) continue;
        worst = bytes;
        worstAt = Stopwatch.GetTimestamp();
    }
    if (worst > 0)
    {
        var end = Stopwatch.GetTimestamp();
        Console.Error.WriteLine($"context {s.Name} worst={worst} collections={collections}"
            + $"->{GC.CollectionCount(0)}/{GC.CollectionCount(1)}/{GC.CollectionCount(2)}"
            + $" total-allocated={allocated}->{GC.GetTotalAllocatedBytes(false)}"
            + $" thread={Environment.CurrentManagedThreadId}"
            + $" worst-after-us={Stopwatch.GetElapsedTime(begin, worstAt).TotalMicroseconds:F0}"
            + $" window-us={Stopwatch.GetElapsedTime(begin, end).TotalMicroseconds:F0}");
    }
    return worst;
}

enum Gate { Info, Zero, NoMore }

sealed record Scenario(
    string Name,
    Gate Gate,
    Func<long>? Value = null,
    Func<List<int>>? Items = null,
    bool Capacity = true,
    Func<Array>? Elements = null);
