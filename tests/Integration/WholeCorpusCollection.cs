// The classes that hold the whole corpus or compile gigabytes run one at a time: side by side they end a runner.
using Xunit;

namespace LinqLite.Integration.Tests;

[CollectionDefinition(nameof(WholeCorpusCollection))]
public sealed class WholeCorpusCollection;
