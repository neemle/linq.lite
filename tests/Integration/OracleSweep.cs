namespace LinqLite.Integration.Tests;

// One run of a chain inside a record: a chain with counts runs once per count tuple, and every run starts "#".
internal sealed record OracleSweep(string Outcome, string Calls);
