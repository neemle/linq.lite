namespace Neemle.LinqLite.Tools;

// One shape on one platform, generator off and on: each figure is the sum over Calls calls.
internal sealed record ShapePair(string Name, string Platform, long Off, long On, long Calls);
