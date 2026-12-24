using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// An int[,] variable may hold a uint[,]: the CLR lets it, System.Linq casts or filters its boxes, so it answers.
internal static class ForeignArray
{
    private const string Source = "source";

    public static CsStatement First(ChainShape shape)
    {
        var stage = shape.Plan.Stages[0];
        var op = stage.Operator;
        var input = shape.SignatureText(0);
        string[] types = OperatorTraits.Maps(op) ? [input, shape.SignatureText(1)] : [input];
        var call = Generic(OperatorTraits.Method(op), types, Opened(shape), Cs.Id(shape.ArgumentName(0)));
        return Unless(shape, call);
    }

    public static CsStatement Terminal(ChainShape shape)
    {
        var kind = shape.Plan.Terminal.Kind;
        var arguments = shape.Plan.Terminal.Arguments.Select(argument => Cs.Id(argument.Name));
        var call = ForeignList.Linq(TerminalForms.Method(kind)).Call([Opened(shape), .. arguments]);
        return Unless(shape, call);
    }

    private static CsStatement Unless(ChainShape shape, CsExpression call)
    {
        var type = Cs.Id(Source).Member("GetType").Call();
        var foreign = Cs.Binary(CsOperator.NotEqual, type, NodeFactory.TypeOf(shape.Root));
        return Cs.If(foreign, Cs.Body(Cs.Return(call)));
    }

    private static CsExpression Opened(ChainShape shape) =>
        Generic(shape.Plan.Opening!.Method, [shape.Plan.ElementType], Cs.Id(Source));

    private static CsExpression Generic(string method, string[] types, params CsExpression[] arguments)
    {
        var target = ForeignList.Linq(method) with
        {
            TypeArguments = new Values<CsType>([.. types.Select(TypeText.Parse)]),
        };
        return target.Call(arguments);
    }
}
