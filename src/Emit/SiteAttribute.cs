using System;
using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// The records the patch step reads: of a method of a query clause, and of the test its chain's call sites open with.
internal static class SiteAttribute
{
    public const string Name = "QuerySiteAttribute";

    public const string GateName = "QueryGateAttribute";

    private const string Framework = "global::System.";

    internal static bool In(IEnumerable<ChainPlan> sites) => sites.Any(site =>
        site.Terminal.Location.Kind == SiteKind.QueryClause
        || site.Stages.Any(stage => stage.Location.Kind == SiteKind.QueryClause));

    internal static CsTypeDeclaration[] Declarations() =>
    [
        Declaration(Name, type => type.Constructor().Public()
            .Parameter(Cs.Int, "version").Parameter(Cs.Type<string>(), "data").Body().End()),
        Declaration(GateName, type => type.Constructor().Public()
            .Parameter(Cs.Type<string>(), "chain").Body().End()),
    ];

    internal static CsAttribute Usage(Location location) =>
        Cs.Attribute(Cs.Type(Name), Cs.AttributeArgument(Cs.Literal(location.Version)),
            Cs.AttributeArgument(Cs.Literal(location.Data)));

    private static CsTypeDeclaration Declaration(
        string name,
        Func<TypeBuilder<FileBuilder>, TypeBuilder<FileBuilder>> constructed) =>
        constructed(Cs.Document(Emitter.Version).Class(name)
                .Attribute(Cs.Attribute(Cs.Type(Framework + "AttributeUsageAttribute"),
                    Cs.AttributeArgument(Methods())))
                .Modifier("file")
                .Sealed()
                .Base(Cs.Type(Framework + "Attribute")))
            .End()
            .Build().Types[0];

    private static CsExpression Methods() =>
        NodeFactory.TypeReference(Cs.Type(Framework + "AttributeTargets")).Member("Method");
}
