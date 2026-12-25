using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Working memory a link keeps in the carrier: an array of the element type, or a set of it.
internal sealed record ScratchUse(string Name, CsType Element, bool Set);
