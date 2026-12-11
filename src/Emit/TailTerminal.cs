using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class TailTerminal
{
    private const string Up = "_up";
    private const string Accumulator = "_acc";

    public static bool Buffered(ChainShape shape) =>
        shape.Plan.Stages.Any(stage => stage.Operator == OperatorKind.Where);

    public static TypeBuilder<FileBuilder> AddTo(TypeBuilder<FileBuilder> type, ChainShape shape, int stage) =>
        type
            .Method(TypeText.Parse(shape.Plan.Terminal.ResultType), TerminalInterface.Method(shape)).Public()
            .Body([.. Statements(shape, stage)])
            .End();

    private static IEnumerable<CsStatement> Statements(ChainShape shape, int stage)
    {
        var self = NodeFactory.This();
        var up = Cs.Id("up");
        yield return Cs.Var("up", NodeFactory.NullForgiving(self.Member(Up)));
        if (shape.Plan.Terminal.Kind != TerminalKind.ToList)
        {
            yield return Cs.Statement(Cs.Assign(self.Member(Accumulator), Cs.Literal(0)));
            yield return Cs.Try(
                Cs.Body(
                    Cs.Statement(up.Member(SourceInterfaces.Run).Call(self)),
                    Cs.Return(self.Member(Accumulator))),
                null,
                Cs.Body(Cs.Statement(Cs.Id("Free").Call())));
            yield break;
        }

        var element = TypeText.Parse(shape.SignatureText(stage + 1));
        var resultType = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var length = up.Member(SourceInterfaces.Length).Call();
        var statements = Buffered(shape)
            ? BufferedStatements(element, resultType, length)
            : SizedStatements(resultType, length);
        foreach (var statement in statements)
        {
            yield return statement;
        }
    }

    private static IEnumerable<CsStatement> SizedStatements(CsType resultType, CsExpression length)
    {
        var self = NodeFactory.This();
        var list = Cs.Id("list");
        var size = Cs.Id("length");
        yield return Cs.Var("length", length);
        yield return Cs.Local(resultType, "list", NodeFactory.New(resultType, size));
        yield return Cs.Statement(ToListNames.Marshal("SetCount").Call(list, size));
        yield return Cs.Statement(Cs.Assign(self.Member("_list"), list));
        yield return Cs.Statement(Cs.Assign(self.Member(Accumulator), Cs.Literal(0)));
        yield return Cs.Try(
            Cs.Body(Cs.Statement(Cs.Id("up").Member(SourceInterfaces.Run).Call(self)), Cs.Return(list)),
            null,
            Cs.Body(Cs.Statement(Cs.Id("Free").Call())));
    }

    private static IEnumerable<CsStatement> BufferedStatements(CsType element, CsType resultType, CsExpression length)
    {
        var self = NodeFactory.This();
        var buffer = Cs.Id("buffer");
        var count = self.Member(Accumulator);
        var pool = ToListNames.SharedPool(element);
        var list = Cs.Id("list");
        yield return Cs.Var("buffer", pool.Member("Rent").Call(length));
        yield return Cs.Statement(Cs.Assign(self.Member("_buffer"), buffer));
        yield return Cs.Statement(Cs.Assign(count, Cs.Literal(0)));
        var filled = NodeFactory.New(ToListNames.Span(element), buffer, Cs.Literal(0), count);
        var guarded = new List<CsStatement>
        {
            Cs.Statement(Cs.Id("up").Member(SourceInterfaces.Run).Call(self)),
            Cs.Local(resultType, "list", NodeFactory.New(resultType, count)),
            Cs.Statement(ToListNames.Marshal("SetCount").Call(list, count)),
            Cs.Statement(filled.Member("CopyTo").Call(ToListNames.Marshal("AsSpan").Call(list))),
            Cs.Return(list),
        };
        var returned = new[]
        {
            Cs.Statement(pool.Member("Return").Call(buffer, ToListNames.HoldsReferences(element))),
            Cs.Statement(Cs.Id("Free").Call()),
        };
        yield return Cs.Try(Cs.Body([.. guarded]), null, Cs.Body(returned));
    }
}
