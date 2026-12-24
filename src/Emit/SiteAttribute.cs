using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The record a method of a query clause carries for the patch step, declared where such a method is.
internal static class SiteAttribute
{
    public const string Name = "QuerySiteAttribute";

    private const string Framework = "global::System.";

    internal static bool In(IEnumerable<ChainPlan> sites) => sites.Any(site =>
        site.Terminal.Location.Kind == SiteKind.QueryClause
        || site.Stages.Any(stage => stage.Location.Kind == SiteKind.QueryClause));

    internal static CsTypeDeclaration Declaration() =>
        Cs.Document(Emitter.Version).Class(Name)
            .Attribute(Cs.Attribute(Cs.Type(Framework + "AttributeUsageAttribute"), Cs.Arg(Methods())))
            .Modifier("file")
            .Sealed()
            .Base(Cs.Type(Framework + "Attribute"))
            .Constructor().Public().Parameter(Cs.Int, "version").Parameter(Cs.Type<string>(), "data").Body().End()
            .End()
            .Build().Types[0];

    internal static CsAttribute Usage(Location location) =>
        Cs.Attribute(Cs.Type(Name), Cs.Arg(Cs.Literal(location.Version)), Cs.Arg(Cs.Literal(location.Data)));

    private static CsExpression Methods() =>
        NodeFactory.TypeReference(Cs.Type(Framework + "AttributeTargets")).Member("Method");
}
