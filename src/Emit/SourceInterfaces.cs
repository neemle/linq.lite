using System.Collections.Generic;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

internal static class SourceInterfaces
{
    public const string Source = "IFusedSource";
    public const string Consumer = "IConsumer";
    public const string Run = "Run";
    public const string Length = "Length";
    public const string Release = "Release";
    public const string Accept = "Accept";

    public static CsType SourceOf(string element) => Cs.Generic(Source, TypeText.Parse(element));

    public static CsType ConsumerOf(string element) => Cs.Generic(Consumer, TypeText.Parse(element));

    public static CsType AcceptResult(bool stops) => Cs.Type(stops ? "bool" : "void");

    public static IEnumerable<CsTypeDeclaration> Declarations(bool stops)
    {
        var item = Cs.TypeParameter("T");
        yield return Cs.Document(Emitter.Version).Interface(Source).Modifier("file").Generic("T")
            .Method(Cs.Type("void"), Run).Parameter(ConsumerOf("T"), "sink").End()
            .Method(Cs.Type("int"), Length).End()
            .Method(Cs.Type("void"), Release).End()
            .End().Build().Types[0];
        yield return Cs.Document(Emitter.Version).Interface(Consumer).Modifier("file").Generic("T")
            .Method(AcceptResult(stops), Accept).Parameter(item, "item").End()
            .End().Build().Types[0];
    }
}
