using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A null test of a value of an open type. `value == null` boxes a value type on each call of a consumer built without
// optimisation; an optimised build removes that box and is given the plain test.
internal static class NullTest
{
    private const string Comparer = "global::System.Collections.Generic.EqualityComparer";

    public static CsExpression Of(bool optimized, CsType type, CsExpression value) =>
        optimized ? Plain(value) : Unboxed(type, value);

    // Only a reference or a Nullable can be null, and a Nullable answers through its comparer, which calls no code of
    // the element type where the other side is null. The box of a reference is the reference itself.
    private static CsExpression Unboxed(CsType type, CsExpression value)
    {
        var named = NodeFactory.TypeOf(type);
        var nullable = NodeFactory.TypeOf(Cs.Nullable(Cs.Type("int")));
        var generic = Cs.Binary(
            CsOperator.AndAlso,
            named.Member("IsGenericType"),
            Cs.Binary(CsOperator.Equal, Definition(named), Definition(nullable)));
        var absent = NodeFactory.TypeReference(Cs.Generic(Comparer, type)).Member("Default").Member("Equals")
            .Call(value, ReducingTerminal.Default());
        return NodeFactory.Conditional(
            named.Member("IsValueType"), Cs.Binary(CsOperator.AndAlso, generic, absent), Plain(value));
    }

    private static CsExpression Definition(CsExpression type) => type.Member("GetGenericTypeDefinition").Call();

    private static CsExpression Plain(CsExpression value) => Cs.Binary(CsOperator.Equal, value, Cs.Literal(null));
}
