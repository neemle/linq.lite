using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// System.Linq's Fill shape: the looping function receives both spans, which costs fewer instructions in x64 JIT code.
internal static class SpanFill
{
    private const string Name = "Fill";
    private const string Direct = "FillList";
    public const string Span = "span";
    private const string Position = "position";
    private const string At = "at";

    public static IEnumerable<CsStatement> Window(ChainShape shape, CsExpression destination)
    {
        var items = Cs.Id(ChainShape.ItemsName);
        var (call, function) = From(shape, Name, (shape.Items, items), destination);
        if (shape.Plan.Root != RootKind.List)
        {
            return [call, function];
        }

        var (direct, listed) = From(shape, Direct, (shape.Root, NodeFactory.Cast(shape.Root, items)), destination);
        var chosen = Cs.If(WindowCopy.Exact(shape), Cs.Body(direct), Cs.Block([call]));
        return [chosen, listed, function];
    }

    private static (CsStatement Call, CsStatement Function) From(
        ChainShape shape,
        string name,
        (CsType Type, CsExpression Argument) source,
        CsExpression destination)
    {
        var position = Cs.Id(Position);
        var at = Cs.Id(At);
        var body = WindowTerminal.Mapped(shape, at, false, value => [Write(position, value)]);
        var loop = Loop(Position, [Arithmetic.Next(position), Arithmetic.Next(at)], body);
        var first = (new CsParameter(Cs.Type("int"), At), Cs.Id(WindowBounds.Min));
        return Called(shape, name, source, destination, loop, [first]);
    }

    private static (CsStatement Call, CsStatement Function) Called(
        ChainShape shape,
        string name,
        (CsType Type, CsExpression Argument) source,
        CsExpression destination,
        CsStatement loop,
        (CsParameter Parameter, CsExpression Argument)[] further)
    {
        var selectors = Selectors(shape).Select(selector => Cs.Id(selector.Name));
        var given = further.Select(pair => pair.Argument);
        var call = Cs.Statement(Cs.Id(name).Call([source.Argument, destination, .. selectors, .. given]));
        var taken = Inputs(shape, source.Type).Select(input => new CsParameter(input.Type, input.Name));
        var function = new CsStatement(StatementKind.LocalFunction, null!, string.Empty)
        {
            Function = new CsMethod(Cs.Type("void"), name)
            {
                Modifiers = new Values<string>(["static"]),
                Attributes = new Values<CsAttribute>([SiteBuilder.Impl("NoInlining")]),
                Parameters = new Values<CsParameter>([.. taken, .. further.Select(pair => pair.Parameter)]),
                Body = Cs.Body([loop]),
            },
        };
        return (call, function);
    }

    public static IEnumerable<(CsType Type, string Name)> Inputs(ChainShape shape, CsType source) =>
    [
        (source, ChainShape.ItemsName),
        (ListBuilderNames.SpanOf(shape.Element(shape.TerminalIndex)), Span),
        .. Selectors(shape),
    ];

    public static IEnumerable<(CsType Type, string Name)> Selectors(ChainShape shape) =>
        Enumerable.Range(0, shape.Stages)
            .Where(stage => !shape.Counted(stage))
            .Select(stage => (shape.Delegate(stage), shape.Local(stage)));

    public static CsStatement Write(CsExpression index, CsExpression value) =>
        Cs.Statement(Cs.Assign(NodeFactory.Index(Cs.Id(Span), index), value));

    public static CsStatement Loop(string counter, CsExpression[] steps, IEnumerable<CsStatement> body)
    {
        var more = Cs.Binary(CsOperator.LessThan, Cs.Id(counter), Cs.Id(Span).Member("Length"));
        return Cs.For(
            NodeFactory.Counter(counter, Cs.Literal(0)), more, new Values<CsExpression>(steps), Cs.Body([.. body]));
    }
}
