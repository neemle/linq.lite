using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// An empty array never takes a carrier (LINQ-235, Architecture Decision version 7, item 19).
internal static class EmptyArray
{
    private const string Source = "source";
    private const string Enumerable = "global::System.Linq.Enumerable";

    public static bool Applies(ChainShape shape) => shape.Plan.Root == RootKind.Array;

    public static bool InInterceptor(ChainShape shape) => !shape.PerSite && Applies(shape);

    public static CsExpression Result(ChainShape shape, int stage) => NodeFactory
        .Generic("global::System.Array", "Empty", TypeText.Parse(shape.SignatureText(stage + 1)))
        .Call();

    public static CsStatement Guard(ChainShape shape, int stage, CsExpression items) => Cs.If(
        Cs.Binary(CsOperator.Equal, items.Member("Length"), Cs.Literal(0)),
        Cs.Body(Cs.Return(Result(shape, stage))));

    public static CsStatement Passed(ChainShape shape, int stage, string argument, CsExpression carrier) =>
        Cs.If(
            Cs.Binary(CsOperator.Equal, carrier, Cs.Literal(null)),
            Cs.Body([.. PassedOn(shape, stage, argument)]));

    public static IEnumerable<CsStatement> PassedOn(ChainShape shape, int stage, string argument)
    {
        yield return Rejected(argument);
        yield return Cs.Return(OperatorTraits.Filters(shape.Plan.Stages[stage].Operator)
            ? Cs.Id(Source)
            : Result(shape, stage));
    }

    public static CsStatement Terminal(ChainShape shape, CsExpression carrier) =>
        Cs.If(Cs.Binary(CsOperator.Equal, carrier, Cs.Literal(null)), Cs.Body([.. Absent(shape)]));

    public static IEnumerable<CsStatement> Absent(ChainShape shape) =>
        TerminalForms.Folds(shape.Plan.Terminal.Kind) ? FoldTerminal.Absent(shape) : Answered(shape);

    private static IEnumerable<CsStatement> Answered(ChainShape shape)
    {
        var kind = shape.Plan.Terminal.Kind;
        return TerminalForms.Result(kind) switch
        {
            ResultForm.Element => [Cs.Return(Classic(shape))],
            _ when TerminalForms.SpanRaise(kind) => [Failures.MissingOverEmptyArray(shape)],
            _ => [.. shape.CheckedArguments.Select(argument => Rejected(argument.Name)), Cs.Return(Answer(shape))],
        };
    }

    private static CsStatement Rejected(string argument) => Cs.If(
        Cs.Binary(CsOperator.Equal, Cs.Id(argument), Cs.Literal(null)),
        Cs.Body(ArgumentChecks.Throw(argument)));

    private static CsExpression Answer(ChainShape shape) => TerminalForms.Result(shape.Plan.Terminal.Kind) switch
    {
        ResultForm.Array => Result(shape, shape.TerminalIndex - 1),
        ResultForm.List => NodeFactory.New(TypeText.Parse(shape.Plan.Terminal.ResultType)),
        ResultForm.Bool => Cs.Literal(shape.Plan.Terminal.Kind == TerminalKind.AllPredicate),
        ResultForm.ElementOrDefault => NodeFactory.NullForgiving(NodeFactory.Default()),
        _ => Cs.Literal(0),
    };

    private static CsExpression Classic(ChainShape shape)
    {
        var terminal = shape.Plan.Terminal;
        var arguments = new[] { Cs.Id(Source) }.Concat(terminal.Arguments.Select(argument => Cs.Id(argument.Name)));
        return NodeFactory.TypeReference(Cs.Type(Enumerable))
            .Member(TerminalForms.Method(terminal.Kind))
            .Call([.. arguments]);
    }
}
