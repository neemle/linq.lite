using System.Linq;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

// An assembly signed with the key of a container cannot be signed again once a query is patched into it, and no
// property of the project shows a container that a source names, so no query is taken and none is reported as taken.
internal static class KeyContainer
{
    private const string Named = "System.Reflection.AssemblyKeyNameAttribute";

    private const string Delayed = "System.Reflection.AssemblyDelaySignAttribute";

    public static GeneratorSettings Applied(GeneratorSettings settings, bool signs) =>
        signs ? settings with { QueryRewrite = false } : settings;

    public static bool Signs(Compilation compilation)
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
