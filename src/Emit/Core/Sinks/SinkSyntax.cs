using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// What the sinks share: the arguments the kernel holds by their names and what System.Linq throws.
internal static class SinkSyntax
{
    public const string NoElements = "Sequence contains no elements";

    public const string NoMatch = "Sequence contains no matching element";

    public static CsExpression Argument(SinkNode node, int at) => Cs.Id(node.Arguments[at].Name);

    public static CsExpression? Given(SinkNode node, string name) =>
        node.Arguments.Any(argument => argument.Name == name) ? Cs.Id(name) : null;

    public static IEnumerable<CsStatement> Refusals(SinkNode node) =>
        FormSignatures.Of(TerminalForms.Argument(node.Kind)).Arguments
            .Where(argument => argument.Checked && node.Arguments.Any(given => given.Name == argument.Name))
            .Select(argument => ArgumentChecks.Rejected(argument.Name));

    public static CsStatement Refusing(SinkNode node, params CsStatement[] answer)
    {
        CsStatement[] all = [.. Refusals(node), .. answer];
        return all.Length == 1 ? all[0] : Cs.Block(all);
    }

    public static CsStatement Raise(string message) => Cs.Throw(NodeFactory.New(
        Cs.Type("global::System.InvalidOperationException"), Cs.Literal(message)));

    public static CsStatement Asked(SinkNode node, CsExpression nothing, params CsType[] types)
    {
        var method = ForeignList.Linq(TerminalForms.Method(node.Kind));
        var written = types.Length == 0 ? method : method with { TypeArguments = new Values<CsType>(types) };
        CsExpression[] arguments = [nothing, .. node.Arguments.Select((_, at) => Argument(node, at))];
        return Cs.Return(written.Call(arguments));
    }

    public static CsStatement Set(CsExpression target, CsExpression value) =>
        Cs.Statement(Cs.Assign(target, value));

    public static CsStatement When(CsExpression test, params CsStatement[] body) => Cs.If(test, Cs.Body(body));

    public static CsExpression Not(CsExpression value) => Cs.Unary(CsOperator.Not, value);

    public static CsExpression Default() => NodeFactory.NullForgiving(NodeFactory.Default());

    public static CsExpression Comparer(string name, CsType type) => NodeFactory
        .TypeReference(Cs.Generic("global::System.Collections.Generic." + name, type))
        .Member("Default");
}
