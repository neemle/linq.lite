using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

public static class LocationAttribute
{
    public const string Namespace = "System.Runtime.CompilerServices";

    public const string Name = "InterceptsLocationAttribute";

    private const string Framework = "global::System.";

    internal static CsTypeDeclaration Declaration() =>
        Cs.Document(Emitter.Version).Class(Name)
            .Attribute(Cs.Attribute(Cs.Type(Framework + "AttributeUsageAttribute"), Cs.AttributeArgument(Methods())))
            .Modifier("file")
            .Sealed()
            .Base(Cs.Type(Framework + "Attribute"))
            .Constructor().Public().Parameter(Cs.Int, "version").Parameter(Cs.Type<string>(), "data").Body().End()
            .End()
            .Build().Types[0];

    private static CsExpression Methods() =>
        NodeFactory.TypeReference(Cs.Type(Framework + "AttributeTargets")).Member("Method");

    internal static CsUsing Alias() => new("global::" + Namespace + "." + Name, Name, false, false);

    internal static CsAttribute Usage(Location location) => location.Kind == SiteKind.Call
        ? Cs.Attribute(Cs.Type("InterceptsLocation"), Cs.AttributeArgument(Cs.Literal(location.Version)),
            Cs.AttributeArgument(Cs.Literal(location.Data)))
        : SiteAttribute.Usage(location);
}
