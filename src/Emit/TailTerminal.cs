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

    public static TypeBuilder<FileBuilder> AddTo(TypeBuilder<FileBuilder> type, ChainShape shape, int stage)
    {
        var result = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var method = type.Method(result, TerminalInterface.Method(shape)).Public();
        foreach (var argument in shape.Plan.Terminal.Arguments)
        {
            method = method.Parameter(TypeText.Parse(argument.TypeText), argument.Name);
        }

        return method.Body([.. Statements(shape, stage)]).End();
    }

    private static IEnumerable<CsStatement> Statements(ChainShape shape, int stage)
    {
        foreach (var statement in Arguments(shape))
        {
            yield return statement;
        }

        yield return Cs.Var("up", NodeFactory.NullForgiving(NodeFactory.This().Member(Up)));
        foreach (var statement in Answer(shape, stage))
        {
            yield return statement;
        }
    }

    private static IEnumerable<CsStatement> Answer(ChainShape shape, int stage)
    {
        if (shape.CheapLength)
        {
            return TailResult.CheapLength();
        }

        if (shape.Seeks)
        {
            return TailElementAt.Statements(shape, stage);
        }

        return shape.Plan.Terminal.Kind == TerminalKind.ToList ? Listed(shape, stage) : Accumulated(shape);
    }

    private static IEnumerable<CsStatement> Listed(ChainShape shape, int stage)
    {
        var element = TypeText.Parse(shape.SignatureText(stage + 1));
        var resultType = TypeText.Parse(shape.Plan.Terminal.ResultType);
        var length = Cs.Id("up").Member(SourceInterfaces.Length).Call();
        return Buffered(shape) ? BufferedStatements(element, resultType, length) : SizedStatements(resultType, length);
    }

    private static IEnumerable<CsStatement> Accumulated(ChainShape shape)
    {
        var self = NodeFactory.This();
        yield return Cs.Statement(Cs.Assign(self.Member(Accumulator), Initial(shape)));
        var run = Cs.Statement(Cs.Id("up").Member(SourceInterfaces.Run).Call(self));
        yield return Cs.Try(
            Cs.Body([run, .. TailResult.Returned(shape)]),
            null,
            Cs.Body(Cs.Statement(Cs.Id("Free").Call())));
    }

    private static CsExpression Initial(ChainShape shape) => TerminalForms.AccumulatesFlag(shape.Plan.Terminal.Kind)
        ? Cs.Literal(shape.Plan.Terminal.Kind == TerminalKind.AllPredicate)
        : Cs.Literal(0);

    private static IEnumerable<CsStatement> Arguments(ChainShape shape)
    {
        var self = NodeFactory.This();
        foreach (var argument in shape.CheckedArguments)
        {
            var name = Cs.Id(argument.Name);
            var release = Cs.Statement(self.Member(SourceInterfaces.Release).Call());
            var missing = Cs.Binary(CsOperator.Equal, name, Cs.Literal(null));
            yield return Cs.If(missing, Cs.Body(release, ArgumentChecks.Throw(argument.Name)));
            yield return Cs.Statement(Cs.Assign(self.Member(TailBuilder.Predicate), name));
        }

        if (TerminalForms.Argument(shape.Plan.Terminal.Kind) == TerminalArgumentForm.Value)
        {
            var value = Cs.Id(shape.Plan.Terminal.Arguments[0].Name);
            yield return Cs.Statement(Cs.Assign(self.Member(TailBuilder.Value), value));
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
