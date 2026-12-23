using LinqLite.Emit;

namespace LinqLite.Integration;

public sealed record CorpusGroup(
    string Method,
    TerminalKind Terminal,
    RootKind Root,
    CorpusLayout Layout,
    string Chain);
