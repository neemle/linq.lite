using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit.Core;

// What the sinks share: the arguments the kernel holds by their names and what System.Linq throws.
internal static class SinkSyntax
{
    private const string Wording = "Refused";

    private const string Worded = "As";

    public static readonly (string Name, string Text) NoElements = ("NoElements", "Sequence contains no elements");

    public static readonly (string Name, string Text) NoMatch =
        ("NoMatch", "Sequence contains no matching element");

    public static readonly (string Name, string Text) MoreThanOneElement =
        ("MoreThanOneElement", "Sequence contains more than one element");

    public static readonly (string Name, string Text) MoreThanOneMatch =
        ("MoreThanOneMatch", "Sequence contains more than one matching element");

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

    public static CsStatement Raise((string Name, string Text) refusal) => Cs.Throw(NodeFactory.New(
        Cs.Type("global::System.InvalidOperationException"),
        Cs.Id(Wording).Member(Worded).Call(Cs.Literal(refusal.Name), Cs.Literal(refusal.Text))));

    public static IEnumerable<CsTypeDeclaration> Words(TerminalKind kind)
    {
        if (!TerminalForms.Raises(kind) && !TerminalForms.Only(kind))
        {
            return [];
        }

        var keys = Cs.Id("keys");
        var asked = NodeFactory.TypeReference(Cs.Type("global::System.AppContext")).Member("TryGetSwitch")
            .Call(Cs.Literal("System.Resources.UseSystemResourceKeys"), NodeFactory.Out(keys));
        var named = Cs.Binary(CsOperator.AndAlso, asked, keys);
        return
        [
            Cs.Document(Emitter.Version).Class(Wording).Modifier("file").Static()
                .Method(Cs.Type("string"), Worded).Public().Static()
                .Parameter(Cs.Type("string"), "name").Parameter(Cs.Type("string"), "text")
                .Body(
                    Cs.Local(Cs.Type("bool"), "keys", Cs.Literal(false)),
                    Cs.Return(NodeFactory.Conditional(named, Cs.Id("name"), Cs.Id("text"))))
                .End().End().Build().Types[0],
        ];
    }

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
