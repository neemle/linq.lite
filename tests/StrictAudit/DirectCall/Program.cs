// Negative control for the generated ToDictionary helper: the first call is compiled (its helper is not user code and holds no LINQ reference), the second is the user's own
// direct call of a framework LINQ operator and must still be LL9002 under Strict.
int[] values = { 5, 3, 9, 1 };
var table = values.ToDictionary(x => x, x => x * 2);
Console.WriteLine(table.Count);
Console.WriteLine(values.TryGetNonEnumeratedCount(out var count) + ":" + count);
