using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

public static class LocationAttribute
{
    public const string Namespace = "System.Runtime.CompilerServices";

    public const string Name = "InterceptsLocationAttribute";

    internal static CsTypeDeclaration Declaration() =>
        Cs.Document(Emitter.Version).Class(Name)
            .Attribute(Cs.Attribute(Cs.Type("AttributeUsage"), Cs.Arg(Cs.Id("AttributeTargets").Member("Method"))))
            .Modifier("file")
            .Sealed()
            .Base(Cs.Type("Attribute"))
            .Constructor().Public().Parameter(Cs.Int, "version").Parameter(Cs.Type<string>(), "data").Body().End()
            .End()
            .Build().Types[0];

    internal static CsUsing Alias() => new("global::" + Namespace + "." + Name, Name, false, false);

    internal static CsAttribute Usage(Location location) =>
        Cs.Attribute(Cs.Type("InterceptsLocation"), Cs.Arg(Cs.Literal(location.Version)),
            Cs.Arg(Cs.Literal(location.Data)));
}
