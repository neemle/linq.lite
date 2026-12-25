using System.Collections.Immutable;

namespace LinqLite.Integration.Tests;

// Rejected: the natural text is no valid C#, which a compilation without the generator has to prove.
internal sealed record CorpusChain(string Label, ImmutableArray<CorpusMethod> Methods, bool Rejected);
