namespace LinqLite.Emit.Core;

// One argument of a link, in the order of the System.Linq method. Inlined null: the loop uses what the site passed.
internal sealed record LinkArgument(
    ArgumentKind Kind,
    string Type,
    string ParamName,
    LinkCheck Check = LinkCheck.NotNull,
    InlinedBody? Inlined = null);
