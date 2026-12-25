using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A call with a type the generated file cannot write is intercepted over its own type parameters and handed on:
// an anonymous join key as object (LINQ-552), an unnamed result as the one parameter the method takes (LINQ-382).
internal static class Forwarder
{
    private const string Unsafe = "global::System.Runtime.CompilerServices.Unsafe";

    private const string Comparer = "global::System.Collections.Generic.IEqualityComparer";

    private const string Source = "TSource";

    private const string Outer = "TOuter";

    private const string Inner = "TInner";

    private const string Key = "TKey";

    private const string Element = "TElement";

    private const string Result = "TResult";

    public static string Forwarded(string name) => name + "_keyed";

    // A link that only reads the unnamed type has the arity of its System.Linq method already.
    public static bool Applies(ChainShape shape, ChainPlan plan, int stage) =>
        plan.Stages[stage].ErasedKey
        || (shape.Names(shape.ElementText(stage + 1)) && !shape.Names(shape.ElementText(stage)));

    public static TypeBuilder<FileBuilder> AddTo(
        TypeBuilder<FileBuilder> type,
        ChainShape shape,
        int stage,
        string name,
        Location location)
    {
        var link = shape.Plan.Stages[stage];
        var result = shape.Names(shape.ElementText(stage + 1)) ? shape.Plan.Unwritten! : Result;
        var (generics, open) = Declared(link.Operator, Cs.TypeParameter(result), result);
        string[] names = [shape.SourceName(stage), .. shape.ArgumentNames(stage)];
        CsType[] closed =
        [
            shape.Taken(stage), shape.SignatureArgument(stage),
            .. link.Rest.Select(argument => TypeText.Parse(argument.Type)),
        ];
        var method = type.Method(Cs.Generic("IEnumerable", Cs.TypeParameter(result)), name).Public().Static();
        foreach (var generic in generics)
        {
            method = method.Generic(generic);
        }

        method = method.Parameter(open[0], names[0], "this");
        for (var at = 1; at < names.Length; at++)
        {
            method = method.Parameter(open[at], names[at]);
        }

        CsExpression[] handed = [.. closed.Select((one, at) => As(one, Cs.Id(names[at])))];
        var called = Cs.Id(Forwarded(name)).Call(handed);
        return method.Attribute(LocationAttribute.Usage(location))
            .Attribute(SiteBuilder.Inlined())
            .Body(Cs.Return(As(Cs.Generic("IEnumerable", Cs.TypeParameter(result)), called)))
            .End();
    }

    // The type parameters and the parameters of the System.Linq method, as many of the latter as the call has.
    private static (string[] Generics, CsType[] Open) Declared(OperatorKind op, CsType made, string result)
    {
        var source = Cs.TypeParameter(Source);
        var key = Cs.TypeParameter(Key);
        if (OperatorTraits.Pairs(op))
        {
            var outer = Cs.TypeParameter(Outer);
            var inner = Cs.TypeParameter(Inner);
            var matched = op == OperatorKind.GroupJoin ? Sequence(inner) : inner;
            return ([Outer, Inner, Key, result],
            [
                Sequence(outer), Sequence(inner), Func(outer, key), Func(inner, key),
                Func(outer, matched, made), Compared(key),
            ]);
        }

        if (op == OperatorKind.Select)
        {
            return ([Source, result], [Sequence(source), Func(source, made)]);
        }

        var element = Cs.TypeParameter(Element);
        var selects = GroupForm.SelectsElements(op);
        var grouped = Func(key, Sequence(selects ? element : source), made);
        List<CsType> open = [Sequence(source), Func(source, key)];
        open.AddRange(selects ? [Func(source, element), grouped] : [grouped]);
        open.Add(Compared(key));
        return (selects ? [Source, Key, Element, result] : [Source, Key, result], [.. open]);
    }

    private static CsType Sequence(CsType element) => Cs.Generic("IEnumerable", element);

    private static CsType Func(params CsType[] types) => Cs.Generic("Func", types);

    private static CsType Compared(CsType key) => Cs.Generic(Comparer, key);

    private static CsExpression As(CsType type, CsExpression value) =>
        NodeFactory.Generic(Unsafe, "As", type).Call(value);
}
