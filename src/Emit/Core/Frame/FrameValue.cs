using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// One value of the root the carrier holds: Cleared where it may keep an object alive after the terminal took it.
internal sealed record FrameValue(CsType Type, CsType Declared, string Local, string Field, bool Cleared);
