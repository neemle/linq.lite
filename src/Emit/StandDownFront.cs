using System.Collections.Generic;
using System.Linq;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Builders;
using Neemle.CSharpComposer.Model;

namespace LinqLite.Emit;

// An optimised build inlines the stand-down of a large method; generic sites stay, lest default code gain a load.
internal static class StandDownFront
{
    private const string Behind = "Own";

    public static (MethodBuilder<TypeBuilder<FileBuilder>> Method, CsStatement[] Mode) Split(
        TypeBuilder<FileBuilder> type,
        ChainShape shape,
        string name,
        Location location,
        CsStatement[] mode)
    {
        if (mode.Length == 0 || !shape.Plan.Optimized || Stays(shape))
        {
            var whole = TerminalBuilder.Signature(type, shape, name);
            return (shape.Compact ? whole : whole.Attribute(LocationAttribute.Usage(location)), mode);
        }

        var fronted = Front(type, shape, name, location, mode);
        return (TerminalBuilder.Signature(fronted, shape, name + Behind), []);
    }

    private static bool Stays(ChainShape shape) => shape.TerminalParameters.Any()
        || (shape.PerSite ? shape.ThroughInterface && !shape.Stepped : shape.FillsAWindow);

    private static TypeBuilder<FileBuilder> Front(
        TypeBuilder<FileBuilder> type,
        ChainShape shape,
        string name,
        Location location,
        CsStatement[] mode)
    {
        CsExpression[] passed =
            [Cs.Id("source"), .. shape.Signature.Arguments.Select(argument => Cs.Id(argument.Name))];
        return TerminalBuilder.Signature(type, shape, name)
            .Attribute(LocationAttribute.Usage(location))
            .Attribute(SiteBuilder.Inlined())
            .Body([.. mode, Cs.Return(Cs.Id(name + Behind).Call(passed))])
            .End();
    }
}
