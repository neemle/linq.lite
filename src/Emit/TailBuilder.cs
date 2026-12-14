using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class TailBuilder
{
    private const string Up = "_up";
    private const string Sink = "_sink";
    private const string Accumulator = "_acc";
    private const string List = "_list";
    private const string Buffer = "_buffer";

    public const string Predicate = "_predicate";
    public const string Result = "_result";

    public static string Name(int stage) => "Tail" + stage;

    public static CsType Type(ChainShape shape, int stage) =>
        Cs.Generic(Name(stage), [.. shape.StageParameters(stage).Select(TypeText.Parse)]);

    public static CsExpression Slot(ChainShape shape, int stage) => NodeFactory
        .GenericName(Name(stage), shape.StageParameters(stage).Select(TypeText.Parse))
        .Member(ChainShape.FreeSlotName);

    public static CsTypeDeclaration Build(ChainShape shape, int stage)
    {
        var last = stage == shape.Plan.Stages.Length - 1;
        var input = shape.SignatureText(stage);
        var output = shape.SignatureText(stage + 1);
        var outputType = TypeText.Parse(output);
        var type = Header(shape, stage, last);
        foreach (var (name, fieldType) in State(shape, stage, last, output))
        {
            type = type.Field(fieldType, name).Internal().End();
        }

        type = type
            .Add(Enumerator(Cs.Generic("IEnumerator", outputType), Cs.Generic("IEnumerable", outputType)))
            .Add(Enumerator(Cs.Type("IEnumerator"), Cs.Type("IEnumerable")))
            .Method(SourceInterfaces.AcceptResult(shape.Stops), SourceInterfaces.Accept).Public()
            .Parameter(TypeText.Parse(input), "item")
            .Body([.. TailAccept.Statements(shape, stage, last)]).End()
            .Method(Cs.Type("void"), "Free").Private().Body([.. Free(shape, stage, last)]).End()
            .Method(Cs.Type("void"), SourceInterfaces.Release).Public().Body([.. Unwind()]).End();
        type = last ? TailTerminal.AddTo(type, shape, stage) : AddSource(type, shape, stage);
        return type.End().Build().Types[0];
    }

    private static TypeBuilder<FileBuilder> Header(ChainShape shape, int stage, bool last)
    {
        var input = shape.SignatureText(stage);
        var output = shape.SignatureText(stage + 1);
        var header = Cs.Document(Emitter.Version).Class(Name(stage)).Modifier("file").Sealed();
        foreach (var parameter in shape.StageParameters(stage))
        {
            header = header.Generic(parameter);
        }

        return header
            .Base(Cs.Generic("IEnumerable", TypeText.Parse(output)))
            .Base(SourceInterfaces.ConsumerOf(input))
            .Base(last ? TerminalInterface.Type(shape) : SourceInterfaces.SourceOf(output))
            .Field(Cs.Nullable(Type(shape, stage)), ChainShape.FreeSlotName)
            .Attribute(Cs.Attribute(Cs.Type("ThreadStatic"))).Internal().Static().End()
            .Field(Cs.Nullable(SourceInterfaces.SourceOf(input)), Up).Internal().End()
            .Field(Cs.Nullable(shape.Delegate(stage)), shape.Field(stage)).Internal().End();
    }

    private static IEnumerable<(string Name, CsType Type)> State(
        ChainShape shape,
        int stage,
        bool last,
        string output) =>
        last
            ? LastState(shape, output)
            : [(Sink, Cs.Nullable(SourceInterfaces.ConsumerOf(output))), .. TailKeep.Fields(shape, stage)];

    private static IEnumerable<(string Name, CsType Type)> LastState(ChainShape shape, string output)
    {
        var kind = shape.Plan.Terminal.Kind;
        yield return (Accumulator, Cs.Type(TerminalForms.AccumulatesFlag(kind) ? "bool" : "int"));
        if (TerminalForms.ReturnsElement(kind))
        {
            yield return (Result, Cs.Nullable(TypeText.Parse(output)));
        }

        foreach (var argument in shape.Plan.Terminal.Arguments)
        {
            yield return (Predicate, Cs.Nullable(TypeText.Parse(argument.TypeText)));
        }

        if (kind == TerminalKind.ToList)
        {
            var element = TypeText.Parse(output);
            yield return TailTerminal.Buffered(shape)
                ? (Buffer, Cs.Nullable(Cs.Array(element, 1)))
                : (List, Cs.Nullable(Cs.Generic("global::System.Collections.Generic.List", element)));
        }
    }

    private static TypeBuilder<FileBuilder> AddSource(TypeBuilder<FileBuilder> type, ChainShape shape, int stage)
    {
        var input = shape.SignatureText(stage);
        var output = shape.SignatureText(stage + 1);
        var up = NodeFactory.NullForgiving(NodeFactory.This().Member(Up));
        var sink = Cs.Id("sink");
        var source = Cs.Statement(up.Member(SourceInterfaces.Run).Call(NodeFactory.This()));
        var run = new List<CsStatement>
        {
            Cs.Statement(Cs.Assign(NodeFactory.This().Member(Sink), sink)),
            Cs.Try(
                Cs.Body([source, .. TailKeep.Deferred(shape, stage)]),
                null,
                Cs.Body(Cs.Statement(Cs.Id("Free").Call()))),
        };
        return type
            .Method(Cs.Type("void"), SourceInterfaces.Run).Public()
            .Parameter(SourceInterfaces.ConsumerOf(output), "sink")
            .Body([.. run]).End()
            .Method(Cs.Type("int"), SourceInterfaces.Length).Public()
            .Body(Cs.Return(up.Member(SourceInterfaces.Length).Call())).End();
    }

    private static IEnumerable<CsStatement> Free(ChainShape shape, int stage, bool last)
    {
        var self = NodeFactory.This();
        yield return Cs.Statement(Cs.Assign(self.Member(Up), Cs.Literal(null)));
        yield return Cs.Statement(Cs.Assign(self.Member(shape.Field(stage)), Cs.Literal(null)));
        if (!last)
        {
            yield return Cs.Statement(Cs.Assign(self.Member(Sink), Cs.Literal(null)));
            foreach (var statement in TailKeep.Free(shape, stage))
            {
                yield return statement;
            }
        }
        else if (shape.Plan.Terminal.Kind == TerminalKind.ToList)
        {
            var held = TailTerminal.Buffered(shape) ? Buffer : List;
            yield return Cs.Statement(Cs.Assign(self.Member(held), Cs.Literal(null)));
        }
        else if (TerminalForms.TakesPredicate(shape.Plan.Terminal.Kind))
        {
            yield return Cs.Statement(Cs.Assign(self.Member(Predicate), Cs.Literal(null)));
        }
        else if (TerminalForms.ReturnsElement(shape.Plan.Terminal.Kind))
        {
            yield return Cs.Statement(Cs.Assign(self.Member(Result), NodeFactory.Default()));
        }

        yield return Cs.Statement(Cs.Assign(Slot(shape, stage), self));
    }

    private static IEnumerable<CsStatement> Unwind()
    {
        var up = Cs.Id("up");
        yield return Cs.Var("up", NodeFactory.This().Member(Up));
        yield return Cs.Statement(Cs.Id("Free").Call());
        yield return Cs.If(
            Cs.Binary(CsOperator.NotEqual, up, Cs.Literal(null)),
            Cs.Body(Cs.Statement(up.Member(SourceInterfaces.Release).Call())));
    }

    private static CsMethod Enumerator(CsType enumerator, CsType enumerable) =>
        NodeFactory.ExplicitInterfaceMethod(
            enumerator,
            "GetEnumerator",
            enumerable,
            Cs.Throw(NodeFactory.New(Cs.Type("NotSupportedException"))));
}
