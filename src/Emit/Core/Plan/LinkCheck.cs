namespace LinqLite.Emit.Core;

// What System.Linq refuses at the link call: nothing, a null, or a size below one.
internal enum LinkCheck
{
    None,
    NotNull,
    AtLeastOne,
}
