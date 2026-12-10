using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class ConstraintText
{
    public static CsConstraint Parse(string text) => text switch
    {
        "class" or "class?" or "struct" or "notnull" or "unmanaged" or "new()" or "default" => Cs.Constraint(text),
        _ => Cs.Constraint(TypeText.Parse(text)),
    };
}
