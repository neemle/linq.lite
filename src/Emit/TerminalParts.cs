using System;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A terminal in parts, for a form whose loop is not its body's own.
internal sealed record TerminalParts(CsStatement[] Before, Func<string, CsStatement> Element, CsStatement After);
