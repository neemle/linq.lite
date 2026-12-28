using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// A fill is one member of its carrier: every body that fills, each arm of a dead Skip among them, calls that one.
internal static class FillMembers
{
    public static CsTypeDeclaration Lifted(CsTypeDeclaration type)
    {
        var fills = new List<CsMethod>();
        CsMember[] members = [.. type.Members.Select(member => member is CsMethod { Body: { } body } method
            ? method with { Body = Without(body, fills) }
            : member)];
        return fills.Count == 0
            ? type
            : type with { Members = new Values<CsMember>([.. members, .. fills.Distinct().Except(Held(members))]) };
    }

    private static IEnumerable<CsMethod> Held(CsMember[] members) =>
        members.OfType<CsMethod>().Where(method => IsFill(method.Name));

    private static bool IsFill(string name) => name is SpanFill.Name or SpanFill.Direct;

    private static CsBody Without(CsBody body, List<CsMethod> fills)
    {
        if (body.Statements.Count == 0)
        {
            return body;
        }

        var kept = new List<CsStatement>();
        foreach (var statement in body.Statements)
        {
            if (statement.Function is { } function && IsFill(function.Name))
            {
                fills.Add(function with { Modifiers = new Values<string>(["internal", "static"]) });
                continue;
            }

            kept.Add(Without(statement, fills));
        }

        return body with { Statements = new Values<CsStatement>([.. kept]) };
    }

    private static CsStatement Without(CsStatement statement, List<CsMethod> fills) => statement with
    {
        Body = statement.Body is { } body ? Without(body, fills) : null,
        Else = statement.Else is { } other ? Without(other, fills) : null,
    };
}
