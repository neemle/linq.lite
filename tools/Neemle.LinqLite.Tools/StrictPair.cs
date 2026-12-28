namespace Neemle.LinqLite.Tools;

// The two builds of one runtime, generator off and on.
internal sealed record StrictPair(string Runtime, StrictBinary Off, StrictBinary On);
