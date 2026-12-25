namespace Neemle.LinqLite.Tools;

internal sealed record BlockFlags(bool InLoop, bool ThrowOnly, bool Caught, Guard Guard);
