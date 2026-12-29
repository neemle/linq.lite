// Patching a fully signed assembly takes its private key, which the package never reads: no query is taken there.
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

internal static class FullSigning
{
    private const string KeyFile = "System.Reflection.AssemblyKeyFileAttribute";

    private const string KeyName = "System.Reflection.AssemblyKeyNameAttribute";

    private const string Delayed = "System.Reflection.AssemblyDelaySignAttribute";

    public static GeneratorSettings Applied(GeneratorSettings settings, Compilation compilation) =>
        settings.QueryRewrite && Of(compilation) ? settings with { QueryRewrite = false } : settings;

    public static bool Of(Compilation compilation)
    {
        var options = compilation.Options;
        var attributes = compilation.Assembly.GetAttributes();
        return !options.PublicSign && Keyed(options, attributes) && !(options.DelaySign ?? attributes.Any(Delays));
    }

    private static bool Keyed(CompilationOptions options, ImmutableArray<AttributeData> attributes) =>
        !string.IsNullOrEmpty(options.CryptoKeyFile)
        || !string.IsNullOrEmpty(options.CryptoKeyContainer)
        || attributes.Any(Names);

    private static bool Names(AttributeData attribute) =>
        attribute.AttributeClass?.ToDisplayString() is KeyFile or KeyName
        && attribute.ConstructorArguments is [{ Value: string { Length: > 0 } }];

    private static bool Delays(AttributeData attribute) =>
        attribute.AttributeClass?.ToDisplayString() == Delayed
        && attribute.ConstructorArguments is [{ Value: true }];
}
