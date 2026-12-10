using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class ConstraintText
{
    public static CsConstraint Parse(string text) => IsKeyword(text) ? Cs.Constraint(text) : Cs.Constraint(TypeText.Parse(text));

    public static bool IsUnderstood(string text) => IsKeyword(text) || TypeText.IsUnderstood(text);

    private static bool IsKeyword(string text) => text is "class" or "class?" or "struct" or "notnull" or "unmanaged" or "new()" or "default";
}
