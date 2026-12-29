namespace LinqLite.Integration.Tests;

// One row of ThrowComparison: the chain, the same System.Linq call and a Make() that builds their inputs.
internal sealed record ThrowRow(string Name, int Links, string Members);
