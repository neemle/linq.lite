using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class IndexFailure
{
    private const string Exception = "ArgumentOutOfRangeException";

    private const string ParameterName = "index";

    private const string Factory = "EmptyArrayIndex";

    private const string Field = "s_" + Factory;

    public static bool Declares(ChainShape shape) =>
        shape.Plan.Terminal.Kind == TerminalKind.ElementAt && shape.Plan.Root == RootKind.Array;

    public static IEnumerable<CsStatement> Statements(ChainShape shape, CsExpression empty)
    {
        if (Declares(shape))
        {
            yield return Cs.If(empty, Cs.Body(Failures.Thrown(Factory)));
        }

        yield return Cs.Throw(NodeFactory.New(Cs.Type(Exception), Cs.Literal(ParameterName)));
    }

    public static TypeBuilder<FileBuilder> AddTo(TypeBuilder<FileBuilder> type)
    {
        var kept = Cs.Id(Field);
        var read = Cs.Assign(kept, Cs.Id("Read" + Factory).Call());
        var message = Cs.Binary(CsOperator.Coalesce, kept, read);
        var created = NodeFactory.New(Cs.Type(Exception), Cs.Literal(ParameterName), message);
        return type
            .Field(Cs.Nullable(Cs.Type("string")), Field).Private().Static().End()
            .Method(Cs.Type(Exception), Factory).Public().Static().Body(Cs.Return(created)).End()
            .Method(Cs.Type("string"), "Read" + Factory).Private().Static().Body(Reading()).End();
    }

    private static CsStatement Reading()
    {
        var empty = NodeFactory.Generic("global::System.Array", "Empty", Cs.Type("int")).Call();
        var method = NodeFactory.Generic("global::System.Linq.Enumerable", "ElementAt", Cs.Type("int"));
        var text = method.Call(empty, Cs.Literal(0)).Member("ToString").Call();
        var message = Cs.Id("raised").Member("Message");
        var suffix = NodeFactory.New(Cs.Type(Exception), Cs.Literal(ParameterName), Cs.Literal(string.Empty));
        var kept = Cs.Binary(CsOperator.Subtract, message.Member("Length"), suffix.Member("Message").Member("Length"));
        var stripped = message.Member("Substring").Call(Cs.Literal(0), kept);
        return Cs.Try(
            Cs.Body(Cs.Return(text)),
            new Values<CsCatch>([Cs.Catch(Cs.Type(Exception), Cs.Body(Cs.Return(stripped)), "raised")]),
            null);
    }
}
