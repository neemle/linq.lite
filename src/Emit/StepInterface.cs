using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class StepInterface
{
    public const string Release = "Release";

    private const string Chain = "chain";

    public static string Name(ChainShape shape) => "IStep" + shape.Level;

    public static string Method(int stage) => "Where" + stage;

    public static string NextMethod(int stage) => "Select" + stage;

    public static CsType Type(ChainShape shape) =>
        Cs.Generic(Name(shape), TypeText.Parse(shape.SignatureText(shape.SelectStage + 1)));

    public static IEnumerable<int> Held(ChainShape shape) => shape.Steps
        ? Enumerable.Range(shape.SelectStage + 1, shape.Stages - shape.SelectStage - 1)
            .Where(stage => shape.Plan.Stages[stage].Operator == OperatorKind.Where)
        : [];

    public static CsTypeDeclaration Declaration(ChainShape shape)
    {
        var element = shape.SignatureText(shape.SelectStage + 1);
        var type = Cs.Document(Emitter.Version).Interface(Name(shape)).Modifier("file").Generic(element)
            .Method(Cs.Type("void"), Release).End();
        foreach (var stage in shape.HeldWheres)
        {
            type = type.Method(Cs.Type("void"), Method(stage))
                .Parameter(shape.SignatureDelegate(stage), shape.ArgumentName(stage)).End();
        }

        if (shape.Next is { } next)
        {
            var output = next.SignatureText(next.SelectStage + 1);
            type = type.Method(Cs.Generic("IEnumerable", TypeText.Parse(output)), NextMethod(next.SelectStage))
                .Generic(output)
                .Parameter(shape.SignatureDelegate(next.SelectStage), shape.ArgumentName(next.SelectStage)).End();
        }

        return type.End().Build().Types[0];
    }

    public static TypeBuilder<FileBuilder> AddTo(TypeBuilder<FileBuilder> type, ChainShape shape)
    {
        type = type.Method(Cs.Type("void"), Release).Public()
            .Body([.. CarrierRelease.Statements(shape, NodeFactory.This())]).End();
        foreach (var stage in shape.HeldWheres)
        {
            type = type.Method(Cs.Type("void"), Method(stage)).Public()
                .Parameter(shape.SignatureDelegate(stage), shape.ArgumentName(stage))
                .Body(StageBuilder.Store(shape, NodeFactory.This(), stage, shape.ArgumentName(stage))).End();
        }

        return shape.Next is { } next ? AddNext(type, shape, next) : type;
    }

    public static IEnumerable<CsStatement> Interceptor(ChainShape shape, int stage, string argument)
    {
        var up = Cs.Id("up");
        var type = Type(shape);
        yield return Cs.Local(type, "up", NodeFactory.Cast(type, Cs.Id("source")));
        yield return NullCheck(up, argument);
        yield return Cs.Statement(up.Member(Method(stage)).Call(Cs.Id(argument)));
        yield return Cs.Return(Cs.Id("source"));
    }

    public static IEnumerable<CsStatement> Chained(ChainShape from, int stage, string argument)
    {
        var up = Cs.Id("up");
        var type = Type(from);
        yield return Cs.Local(type, "up", NodeFactory.Cast(type, Cs.Id("source")));
        yield return NullCheck(up, argument);
        yield return Cs.Return(up.Member(NextMethod(stage)).Call(Cs.Id(argument)));
    }

    private static CsStatement NullCheck(CsExpression up, string argument) => Cs.If(
        Cs.Binary(CsOperator.Equal, Cs.Id(argument), Cs.Literal(null)),
        Cs.Body(Cs.Statement(up.Member(Release).Call()), ArgumentChecks.Throw(argument)));

    private static TypeBuilder<FileBuilder> AddNext(TypeBuilder<FileBuilder> type, ChainShape shape, ChainShape next)
    {
        var stage = next.SelectStage;
        var output = next.SignatureText(stage + 1);
        var argument = shape.ArgumentName(stage);
        return type.Method(Cs.Generic("IEnumerable", TypeText.Parse(output)), NextMethod(stage)).Public()
            .Generic(output)
            .Parameter(shape.SignatureDelegate(stage), argument)
            .Body([.. Next(shape, next, stage, argument)]).End();
    }

    private static IEnumerable<CsStatement> Next(ChainShape shape, ChainShape next, int stage, string argument)
    {
        var chain = Cs.Id(Chain);
        var self = NodeFactory.This();
        foreach (var statement in StageBuilder.Acquire(next))
        {
            yield return statement;
        }

        yield return Cs.Statement(Cs.Assign(
            chain.Member(ChainShape.SourceFieldName),
            self.Member(ChainShape.SourceFieldName)));
        for (var copied = 0; copied < shape.Stages; copied++)
        {
            yield return Cs.Statement(Cs.Assign(chain.Member(next.Field(copied)), self.Member(shape.Field(copied))));
        }

        yield return StageBuilder.Store(next, chain, stage, argument);
        foreach (var statement in CarrierRelease.Statements(shape, self))
        {
            yield return statement;
        }

        yield return Cs.Return(chain);
    }
}
