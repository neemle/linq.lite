using LinqLite.Emit;
using LinqLite.Emit.Core;

namespace LinqLite.Integration.Tests;

// One site of the compiled differential: the links, the terminal and the root they are written over.
internal sealed record PlanSite(string Links, TerminalKind Sink, SourceKind Source);
