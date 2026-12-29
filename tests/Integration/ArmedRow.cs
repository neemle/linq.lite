namespace LinqLite.Integration.Tests;

// The links of one chain and what System.Linq hands to its lambdas: the elements from From up to Upto, and to the
// selector W.G no element but Only. A call for any other element throws.
internal sealed record ArmedRow(string Links, int Upto = 0, int Only = 0, int From = 1);
