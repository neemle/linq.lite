namespace LinqLite.Emit.Core;

// The lambda of one link. Inlined null: the loop invokes the delegate the site passed.
internal sealed record LambdaBinding(string DelegateType, string ParamName, InlinedBody? Inlined = null);
