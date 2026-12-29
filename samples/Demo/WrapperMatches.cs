// The other enumerating terminals over Append, Prepend and Concat, on a bare array and list.
static class WrapperMatches
{
    public static Scenario[] All(int[] data, List<int> list, Func<int, bool> big, Func<int, int> twice) =>
        [.. Arrays(data, [8, 9], [8, 9], big, twice), .. Lists(list, [8, 9], [8, 9], big, twice)];

    private static Scenario[] Arrays(
        int[] data, int[] tail, List<int> tailList, Func<int, bool> big, Func<int, int> twice) =>
    [
        new("append-any-predicate", Gate.Zero, () =>
            data.Append(8).Any(x => x > 8) ? 1 : 0),
        new("append-first-or-default", Gate.Zero, () =>
            data.Append(8).FirstOrDefault()),
        new("append-last-or-default", Gate.Zero, () =>
            data.Append(8).LastOrDefault()),
        new("append-first-predicate", Gate.Zero, () =>
            data.Append(8).First(big)),
        new("append-first-or-default-predicate", Gate.Zero, () =>
            data.Append(8).FirstOrDefault(x => x > 90)),
        new("append-last-or-default-predicate", Gate.Zero, () =>
            data.Append(8).LastOrDefault(x => x > 90)),
        new("append-single", Gate.Zero, () =>
            data.Append(8).Where(x => x == 4).Single()),
        new("append-single-or-default", Gate.Zero, () =>
            data.Append(8).Where(x => x == 90).SingleOrDefault()),
        new("append-single-predicate", Gate.Zero, () =>
            data.Append(8).Single(x => x == 4)),
        new("append-single-or-default-predicate", Gate.Zero, () =>
            data.Append(8).SingleOrDefault(x => x == 4)),
        new("append-min", Gate.Zero, () =>
            data.Append(8).Min()),
        new("append-aggregate", Gate.Zero, () =>
            data.Append(8).Aggregate((t, x) => t * 3 + x)),
        new("append-aggregate-selector", Gate.Zero, () =>
            data.Append(8).Aggregate(1, (t, x) => t + x, t => t * 2)),
        new("prepend-any-predicate", Gate.Zero, () =>
            data.Prepend(8).Any(x => x > 8) ? 1 : 0),
        new("prepend-first-or-default", Gate.Zero, () =>
            data.Prepend(8).FirstOrDefault()),
        new("prepend-last-or-default", Gate.Zero, () =>
            data.Prepend(8).LastOrDefault()),
        new("prepend-first-predicate", Gate.Zero, () =>
            data.Prepend(8).First(big)),
        new("prepend-first-or-default-predicate", Gate.Zero, () =>
            data.Prepend(8).FirstOrDefault(x => x > 90)),
        new("prepend-last-or-default-predicate", Gate.Zero, () =>
            data.Prepend(8).LastOrDefault(x => x > 90)),
        new("prepend-single", Gate.Zero, () =>
            data.Prepend(8).Where(x => x == 4).Single()),
        new("prepend-single-or-default", Gate.Zero, () =>
            data.Prepend(8).Where(x => x == 90).SingleOrDefault()),
        new("prepend-single-predicate", Gate.Zero, () =>
            data.Prepend(8).Single(x => x == 4)),
        new("prepend-single-or-default-predicate", Gate.Zero, () =>
            data.Prepend(8).SingleOrDefault(x => x == 4)),
        new("prepend-min", Gate.Zero, () =>
            data.Prepend(8).Min()),
        new("prepend-aggregate", Gate.Zero, () =>
            data.Prepend(8).Aggregate((t, x) => t * 3 + x)),
        new("prepend-aggregate-selector", Gate.Zero, () =>
            data.Prepend(8).Aggregate(1, (t, x) => t + x, t => t * 2)),
        new("concat-any-predicate", Gate.Zero, () =>
            data.Concat(tail).Any(x => x > 8) ? 1 : 0),
        new("concat-first-or-default", Gate.Zero, () =>
            data.Concat(tail).FirstOrDefault()),
        new("concat-last-or-default", Gate.Zero, () =>
            data.Concat(tail).LastOrDefault()),
        new("concat-first-predicate", Gate.Zero, () =>
            data.Concat(tail).First(big)),
        new("concat-first-or-default-predicate", Gate.Zero, () =>
            data.Concat(tail).FirstOrDefault(x => x > 90)),
        new("concat-last-or-default-predicate", Gate.Zero, () =>
            data.Concat(tail).LastOrDefault(x => x > 90)),
        new("concat-single", Gate.Zero, () =>
            data.Concat(tail).Where(x => x == 4).Single()),
        new("concat-single-or-default", Gate.Zero, () =>
            data.Concat(tail).Where(x => x == 90).SingleOrDefault()),
        new("concat-single-predicate", Gate.Zero, () =>
            data.Concat(tail).Single(x => x == 4)),
        new("concat-single-or-default-predicate", Gate.Zero, () =>
            data.Concat(tail).SingleOrDefault(x => x == 4)),
        new("concat-min", Gate.Zero, () =>
            data.Concat(tail).Min()),
        new("concat-aggregate", Gate.Zero, () =>
            data.Concat(tail).Aggregate((t, x) => t * 3 + x)),
        new("concat-aggregate-selector", Gate.Zero, () =>
            data.Concat(tail).Aggregate(1, (t, x) => t + x, t => t * 2)),
        new("where-append-any-predicate", Gate.Zero, () =>
            data.Where(big).Append(8).Any(x => x > 8) ? 1 : 0),
        new("where-append-first-or-default", Gate.Zero, () =>
            data.Where(big).Append(8).FirstOrDefault()),
        new("where-append-last-or-default", Gate.Zero, () =>
            data.Where(big).Append(8).LastOrDefault()),
        new("where-append-first-predicate", Gate.Zero, () =>
            data.Where(big).Append(8).First(big)),
        new("where-append-first-or-default-predicate", Gate.Zero, () =>
            data.Where(big).Append(8).FirstOrDefault(x => x > 90)),
        new("where-append-last-or-default-predicate", Gate.Zero, () =>
            data.Where(big).Append(8).LastOrDefault(x => x > 90)),
        new("where-append-single", Gate.Zero, () =>
            data.Where(big).Append(8).Where(x => x == 4).Single()),
        new("where-append-single-or-default", Gate.Zero, () =>
            data.Where(big).Append(8).Where(x => x == 90).SingleOrDefault()),
        new("where-append-single-predicate", Gate.Zero, () =>
            data.Where(big).Append(8).Single(x => x == 4)),
        new("where-append-single-or-default-predicate", Gate.Zero, () =>
            data.Where(big).Append(8).SingleOrDefault(x => x == 4)),
        new("where-append-min", Gate.Zero, () =>
            data.Where(big).Append(8).Min()),
        new("where-append-aggregate", Gate.Zero, () =>
            data.Where(big).Append(8).Aggregate((t, x) => t * 3 + x)),
        new("where-append-aggregate-selector", Gate.Zero, () =>
            data.Where(big).Append(8).Aggregate(1, (t, x) => t + x, t => t * 2)),
        new("select-concat-any-predicate", Gate.Zero, () =>
            data.Select(twice).Concat(tailList).Any(x => x > 8) ? 1 : 0),
        new("select-concat-first-or-default", Gate.Zero, () =>
            data.Select(twice).Concat(tailList).FirstOrDefault()),
        new("select-concat-last-or-default", Gate.Zero, () =>
            data.Select(twice).Concat(tailList).LastOrDefault()),
        new("select-concat-first-predicate", Gate.Zero, () =>
            data.Select(twice).Concat(tailList).First(big)),
        new("select-concat-first-or-default-predicate", Gate.Zero, () =>
            data.Select(twice).Concat(tailList).FirstOrDefault(x => x > 90)),
        new("select-concat-last-or-default-predicate", Gate.Zero, () =>
            data.Select(twice).Concat(tailList).LastOrDefault(x => x > 90)),
        new("select-concat-single", Gate.Zero, () =>
            data.Select(twice).Concat(tailList).Where(x => x == 4).Single()),
        new("select-concat-single-or-default", Gate.Zero, () =>
            data.Select(twice).Concat(tailList).Where(x => x == 90).SingleOrDefault()),
        new("select-concat-single-predicate", Gate.Zero, () =>
            data.Select(twice).Concat(tailList).Single(x => x == 4)),
        new("select-concat-single-or-default-predicate", Gate.Zero, () =>
            data.Select(twice).Concat(tailList).SingleOrDefault(x => x == 4)),
        new("select-concat-min", Gate.Zero, () =>
            data.Select(twice).Concat(tailList).Min()),
        new("select-concat-aggregate", Gate.Zero, () =>
            data.Select(twice).Concat(tailList).Aggregate((t, x) => t * 3 + x)),
        new("select-concat-aggregate-selector", Gate.Zero, () =>
            data.Select(twice).Concat(tailList).Aggregate(1, (t, x) => t + x, t => t * 2)),
    ];

    private static Scenario[] Lists(
        List<int> list, int[] tail, List<int> tailList, Func<int, bool> big, Func<int, int> twice) =>
    [
        new("list-append-any-predicate", Gate.Zero, () =>
            list.Append(8).Any(x => x > 8) ? 1 : 0),
        new("list-append-first-or-default", Gate.Zero, () =>
            list.Append(8).FirstOrDefault()),
        new("list-append-last-or-default", Gate.Zero, () =>
            list.Append(8).LastOrDefault()),
        new("list-append-first-predicate", Gate.Zero, () =>
            list.Append(8).First(big)),
        new("list-append-first-or-default-predicate", Gate.Zero, () =>
            list.Append(8).FirstOrDefault(x => x > 90)),
        new("list-append-last-or-default-predicate", Gate.Zero, () =>
            list.Append(8).LastOrDefault(x => x > 90)),
        new("list-append-single", Gate.Zero, () =>
            list.Append(8).Where(x => x == 4).Single()),
        new("list-append-single-or-default", Gate.Zero, () =>
            list.Append(8).Where(x => x == 90).SingleOrDefault()),
        new("list-append-single-predicate", Gate.Zero, () =>
            list.Append(8).Single(x => x == 4)),
        new("list-append-single-or-default-predicate", Gate.Zero, () =>
            list.Append(8).SingleOrDefault(x => x == 4)),
        new("list-append-min", Gate.Zero, () =>
            list.Append(8).Min()),
        new("list-append-aggregate", Gate.Zero, () =>
            list.Append(8).Aggregate((t, x) => t * 3 + x)),
        new("list-append-aggregate-selector", Gate.Zero, () =>
            list.Append(8).Aggregate(1, (t, x) => t + x, t => t * 2)),
        new("list-prepend-any-predicate", Gate.Zero, () =>
            list.Prepend(8).Any(x => x > 8) ? 1 : 0),
        new("list-prepend-first-or-default", Gate.Zero, () =>
            list.Prepend(8).FirstOrDefault()),
        new("list-prepend-last-or-default", Gate.Zero, () =>
            list.Prepend(8).LastOrDefault()),
        new("list-prepend-first-predicate", Gate.Zero, () =>
            list.Prepend(8).First(big)),
        new("list-prepend-first-or-default-predicate", Gate.Zero, () =>
            list.Prepend(8).FirstOrDefault(x => x > 90)),
        new("list-prepend-last-or-default-predicate", Gate.Zero, () =>
            list.Prepend(8).LastOrDefault(x => x > 90)),
        new("list-prepend-single", Gate.Zero, () =>
            list.Prepend(8).Where(x => x == 4).Single()),
        new("list-prepend-single-or-default", Gate.Zero, () =>
            list.Prepend(8).Where(x => x == 90).SingleOrDefault()),
        new("list-prepend-single-predicate", Gate.Zero, () =>
            list.Prepend(8).Single(x => x == 4)),
        new("list-prepend-single-or-default-predicate", Gate.Zero, () =>
            list.Prepend(8).SingleOrDefault(x => x == 4)),
        new("list-prepend-min", Gate.Zero, () =>
            list.Prepend(8).Min()),
        new("list-prepend-aggregate", Gate.Zero, () =>
            list.Prepend(8).Aggregate((t, x) => t * 3 + x)),
        new("list-prepend-aggregate-selector", Gate.Zero, () =>
            list.Prepend(8).Aggregate(1, (t, x) => t + x, t => t * 2)),
        new("list-concat-any-predicate", Gate.Zero, () =>
            list.Concat(tailList).Any(x => x > 8) ? 1 : 0),
        new("list-concat-first-or-default", Gate.Zero, () =>
            list.Concat(tailList).FirstOrDefault()),
        new("list-concat-last-or-default", Gate.Zero, () =>
            list.Concat(tailList).LastOrDefault()),
        new("list-concat-first-predicate", Gate.Zero, () =>
            list.Concat(tailList).First(big)),
        new("list-concat-first-or-default-predicate", Gate.Zero, () =>
            list.Concat(tailList).FirstOrDefault(x => x > 90)),
        new("list-concat-last-or-default-predicate", Gate.Zero, () =>
            list.Concat(tailList).LastOrDefault(x => x > 90)),
        new("list-concat-single", Gate.Zero, () =>
            list.Concat(tailList).Where(x => x == 4).Single()),
        new("list-concat-single-or-default", Gate.Zero, () =>
            list.Concat(tailList).Where(x => x == 90).SingleOrDefault()),
        new("list-concat-single-predicate", Gate.Zero, () =>
            list.Concat(tailList).Single(x => x == 4)),
        new("list-concat-single-or-default-predicate", Gate.Zero, () =>
            list.Concat(tailList).SingleOrDefault(x => x == 4)),
        new("list-concat-min", Gate.Zero, () =>
            list.Concat(tailList).Min()),
        new("list-concat-aggregate", Gate.Zero, () =>
            list.Concat(tailList).Aggregate((t, x) => t * 3 + x)),
        new("list-concat-aggregate-selector", Gate.Zero, () =>
            list.Concat(tailList).Aggregate(1, (t, x) => t + x, t => t * 2)),
        new("list-where-append-any-predicate", Gate.Zero, () =>
            list.Where(big).Append(8).Any(x => x > 8) ? 1 : 0),
        new("list-where-append-first-or-default", Gate.Zero, () =>
            list.Where(big).Append(8).FirstOrDefault()),
        new("list-where-append-last-or-default", Gate.Zero, () =>
            list.Where(big).Append(8).LastOrDefault()),
        new("list-where-append-first-predicate", Gate.Zero, () =>
            list.Where(big).Append(8).First(big)),
        new("list-where-append-first-or-default-predicate", Gate.Zero, () =>
            list.Where(big).Append(8).FirstOrDefault(x => x > 90)),
        new("list-where-append-last-or-default-predicate", Gate.Zero, () =>
            list.Where(big).Append(8).LastOrDefault(x => x > 90)),
        new("list-where-append-single", Gate.Zero, () =>
            list.Where(big).Append(8).Where(x => x == 4).Single()),
        new("list-where-append-single-or-default", Gate.Zero, () =>
            list.Where(big).Append(8).Where(x => x == 90).SingleOrDefault()),
        new("list-where-append-single-predicate", Gate.Zero, () =>
            list.Where(big).Append(8).Single(x => x == 4)),
        new("list-where-append-single-or-default-predicate", Gate.Zero, () =>
            list.Where(big).Append(8).SingleOrDefault(x => x == 4)),
        new("list-where-append-min", Gate.Zero, () =>
            list.Where(big).Append(8).Min()),
        new("list-where-append-aggregate", Gate.Zero, () =>
            list.Where(big).Append(8).Aggregate((t, x) => t * 3 + x)),
        new("list-where-append-aggregate-selector", Gate.Zero, () =>
            list.Where(big).Append(8).Aggregate(1, (t, x) => t + x, t => t * 2)),
        new("list-select-concat-any-predicate", Gate.Zero, () =>
            list.Select(twice).Concat(tail).Any(x => x > 8) ? 1 : 0),
        new("list-select-concat-first-or-default", Gate.Zero, () =>
            list.Select(twice).Concat(tail).FirstOrDefault()),
        new("list-select-concat-last-or-default", Gate.Zero, () =>
            list.Select(twice).Concat(tail).LastOrDefault()),
        new("list-select-concat-first-predicate", Gate.Zero, () =>
            list.Select(twice).Concat(tail).First(big)),
        new("list-select-concat-first-or-default-predicate", Gate.Zero, () =>
            list.Select(twice).Concat(tail).FirstOrDefault(x => x > 90)),
        new("list-select-concat-last-or-default-predicate", Gate.Zero, () =>
            list.Select(twice).Concat(tail).LastOrDefault(x => x > 90)),
        new("list-select-concat-single", Gate.Zero, () =>
            list.Select(twice).Concat(tail).Where(x => x == 4).Single()),
        new("list-select-concat-single-or-default", Gate.Zero, () =>
            list.Select(twice).Concat(tail).Where(x => x == 90).SingleOrDefault()),
        new("list-select-concat-single-predicate", Gate.Zero, () =>
            list.Select(twice).Concat(tail).Single(x => x == 4)),
        new("list-select-concat-single-or-default-predicate", Gate.Zero, () =>
            list.Select(twice).Concat(tail).SingleOrDefault(x => x == 4)),
        new("list-select-concat-min", Gate.Zero, () =>
            list.Select(twice).Concat(tail).Min()),
        new("list-select-concat-aggregate", Gate.Zero, () =>
            list.Select(twice).Concat(tail).Aggregate((t, x) => t * 3 + x)),
        new("list-select-concat-aggregate-selector", Gate.Zero, () =>
            list.Select(twice).Concat(tail).Aggregate(1, (t, x) => t + x, t => t * 2)),
    ];
}
