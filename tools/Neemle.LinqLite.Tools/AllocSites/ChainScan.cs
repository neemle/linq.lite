using System.Collections.Immutable;

namespace Neemle.LinqLite.Tools;

// Found: the image has the one method of the entry. Entered: that method calls generated code.
internal sealed record ChainScan(bool Found, bool Entered, ImmutableArray<FoundSite> Sites);
