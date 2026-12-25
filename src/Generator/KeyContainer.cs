using System.Linq;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

// A container key cannot re-sign a patched assembly and a source may name one: then no query is taken or reported.
internal static class KeyContainer
{
    private const string Named = "System.Reflection.AssemblyKeyNameAttribute";

    private const string Delayed = "System.Reflection.AssemblyDelaySignAttribute";

    // The compilation is read only where the step is on.
    public static GeneratorSettings Applied(GeneratorSettings settings, Compilation compilation) =>
        settings.QueryRewrite && Signs(compilation) ? settings with { QueryRewrite = false } : settings;

    private static bool Signs(Compilation compilation)
    {
        var options = compilation.Options;
        if (options.PublicSign || options.DelaySign == true)
        {
            return false;
        }

        var attributes = compilation.Assembly.GetAttributes();
        var named = !string.IsNullOrEmpty(options.CryptoKeyContainer)
            || attributes.Any(attribute => attribute.AttributeClass?.ToDisplayString() == Named);
        return named && !attributes.Any(attribute => attribute.AttributeClass?.ToDisplayString() == Delayed
            && attribute.ConstructorArguments is [{ Value: true }]);
    }
}
