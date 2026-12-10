using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class LocationAttribute
{
    public const string Namespace = "System.Runtime.CompilerServices";

    private const string Name = "InterceptsLocationAttribute";

    public static CsTypeDeclaration Declaration() =>
        Cs.Document(Emitter.Version).Class(Name)
            .Attribute(Cs.Attribute(Cs.Type("AttributeUsage"), Cs.Arg(Cs.Id("AttributeTargets").Member("Method"))))
            .Modifier("file")
            .Sealed()
            .Base(Cs.Type("Attribute"))
            .Constructor().Public().Parameter(Cs.Int, "version").Parameter(Cs.Type<string>(), "data").Body().End()
            .End()
            .Build().Types[0];

    public static CsAttribute Usage(Location location) =>
        Cs.Attribute(Cs.Type("InterceptsLocation"), Cs.Arg(Cs.Literal(location.Version)), Cs.Arg(Cs.Literal(location.Data)));
}
