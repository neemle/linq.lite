using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// One more element behind the source: when it holds, the value goes through the stages behind the link.
internal sealed record LoopTail(int Link, CsExpression When, CsType Type, CsExpression Value);
