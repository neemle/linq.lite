namespace LinqLite.Integration.Tests;

// One row of ThrowComparison. Members are the members of the row's class: the chain, the same System.Linq call and a
// static Probe Make() that builds their inputs and returns both. Links is what the generator intercepts in them.
internal sealed record ThrowRow(string Name, int Links, string Members);
