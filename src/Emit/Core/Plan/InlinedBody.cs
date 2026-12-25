using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// The body of a lambda as a model, not text; it names its one parameter by Parameter.
internal sealed record InlinedBody(string Parameter, CsExpression Body);
