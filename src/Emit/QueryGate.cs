using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// Every call site of a chain with query clauses is System.Linq's own call until the patch step has taken the chain.
internal static class QueryGate
{
    private const string Method = "Patched";

    public static TypeBuilder<FileBuilder> AddTo(TypeBuilder<FileBuilder> type, ChainPlan plan, int site) =>
        Chain(plan) is not { } chain
            ? type
            : type.Method(Cs.Type("bool"), Method + site).Internal().Static()
                .Attribute(Cs.Attribute(Cs.Type(SiteAttribute.GateName), Cs.AttributeArgument(Cs.Literal(chain))))
                .Body(Cs.Return(Cs.Literal(false))).End();

    public static IEnumerable<CsStatement> Before(ChainPlan plan, Location location, int site, CsStatement linq) =>
        location.Kind == SiteKind.Call && Chain(plan) is not null
            ?
            [
                Cs.If(
                    Cs.Binary(CsOperator.Equal, Cs.Id(Method + site).Call(), Cs.Literal(false)),
                    Cs.Body(linq)),
            ]
            : [];

    private static string? Chain(ChainPlan plan) => plan.Stages
        .Where(stage => stage.Location.Kind == SiteKind.QueryClause)
        .Select(stage => stage.Location.Data.Split(';')[0])
        .FirstOrDefault();
}
