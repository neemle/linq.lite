// The classes that read the whole corpus or its records, or compile gigabytes, run one at a time.
using Xunit;

namespace LinqLite.Integration.Tests;

[CollectionDefinition(nameof(WholeCorpusCollection))]
public sealed class WholeCorpusCollection;
