using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// An anonymous key has no name: the call is intercepted generically and handed on with object keys (LINQ-552).
internal static class KeyForwarder
{
    private const string Unsafe = "global::System.Runtime.CompilerServices.Unsafe";

    private const string Outer = "TOuter";

    private const string Inner = "TInner";

    private const string Key = "TKey";

    private const string Result = "TResult";

    public static string Forwarded(string name) => name + "_keyed";

    public static TypeBuilder<FileBuilder> AddTo(
        TypeBuilder<FileBuilder> type,
        ChainShape shape,
        int stage,
        string name,
        Location location)
    {
        var link = shape.Plan.Stages[stage];
        var outer = Cs.TypeParameter(Outer);
        var inner = Cs.TypeParameter(Inner);
        var key = Cs.TypeParameter(Key);
        var result = Cs.TypeParameter(Result);
        var matched = link.Operator == OperatorKind.GroupJoin ? Cs.Generic("IEnumerable", inner) : inner;
        (CsType Open, CsType Closed, string Name)[] taken =
        [
            (Cs.Generic("IEnumerable", outer), shape.Taken(stage), shape.SourceName(stage)),
            (Cs.Generic("IEnumerable", inner), shape.SignatureArgument(stage), shape.ArgumentName(stage)),
            (Cs.Generic("Func", outer, key), Closed(link, 0), link.Rest[0].ParamName),
            (Cs.Generic("Func", inner, key), Closed(link, 1), link.Rest[1].ParamName),
            (Cs.Generic("Func", outer, matched, result), Closed(link, 2), link.Rest[2].ParamName),
        ];
        var method = type.Method(Cs.Generic("IEnumerable", result), name).Public().Static()
            .Generic(Outer).Generic(Inner).Generic(Key).Generic(Result)
            .Parameter(taken[0].Open, taken[0].Name, "this");
        foreach (var one in taken.Skip(1))
        {
            method = method.Parameter(one.Open, one.Name);
        }

        CsExpression[] handed = [.. taken.Select(one => As(one.Closed, Cs.Id(one.Name)))];
        var called = Cs.Id(Forwarded(name)).Call(handed);
        return method.Attribute(LocationAttribute.Usage(location))
            .Attribute(SiteBuilder.Inlined())
            .Body(Cs.Return(As(Cs.Generic("IEnumerable", result), called)))
            .End();
    }

    private static CsType Closed(Stage link, int at) => TypeText.Parse(link.Rest[at].Type);

    private static CsExpression As(CsType type, CsExpression value) =>
        NodeFactory.Generic(Unsafe, "As", type).Call(value);
}
