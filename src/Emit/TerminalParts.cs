using System;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A terminal in parts, for a form whose loop is not its body's own: what stands before the loop, the statement of one
// element (given the name that holds it) and the answer after the loop.
internal sealed record TerminalParts(CsStatement[] Before, Func<string, CsStatement> Element, CsStatement After);
