using Neemle.LinqLite.Tools;

namespace LinqLite.Integration.Tests;

// One method of the corpus: it writes exactly one chain, whose cell is known here and not read from generated code.
internal sealed record CorpusMethod(string Name, string Text, Cell Cell);
