// R3: a query the planner lowers completely. Strict must build, the emitted assembly must hold no framework LINQ reference, and the report must say the final audit completed.
int[] values = { 5, 3, 9, 1 };
var doubled = values.Where(x => x > 2).Select(x => x * 2).ToArray();
Console.WriteLine(string.Join(",", doubled));

// A compiled ToDictionary: its generated helper must hold no framework LINQ reference either (the helper sizes the table itself and never calls TryGetNonEnumeratedCount).
var table = values.ToDictionary(x => x, x => x * 2);
Console.WriteLine(table.Count);
