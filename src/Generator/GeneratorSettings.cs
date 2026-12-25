using System;
using System.Globalization;
using System.Threading;
using Microsoft.CodeAnalysis.Diagnostics;

namespace LinqLite.Generator;

internal readonly record struct GeneratorSettings(
    bool Enabled,
    bool Embedded,
    string? UnsupportedTarget,
    bool QueryRewrite = false)
{
    public const string EnabledProperty = "build_property.LinqLiteEnabled";

    public const string EmbeddedProperty = "build_property.LinqLiteEmbedded";

    public const string QueryRewriteProperty = "build_property.LinqLiteQueryRewrite";

    public const string TargetIdentifierProperty = "build_property.TargetFrameworkIdentifier";

    public const string TargetVersionProperty = "build_property.TargetFrameworkVersion";

    private const string SupportedIdentifier = ".NETCoreApp";

    private const int LowestSupportedMajor = 10;

    public bool Active => Enabled && !Embedded && UnsupportedTarget is null;

    public string? StandDownTarget => Enabled && !Embedded ? UnsupportedTarget : null;

    public static GeneratorSettings From(AnalyzerConfigOptionsProvider provider, CancellationToken cancellationToken)
    {
        provider.GlobalOptions.TryGetValue(EnabledProperty, out var enabled);
        provider.GlobalOptions.TryGetValue(EmbeddedProperty, out var embedded);
        provider.GlobalOptions.TryGetValue(TargetIdentifierProperty, out var identifier);
        provider.GlobalOptions.TryGetValue(TargetVersionProperty, out var version);
        provider.GlobalOptions.TryGetValue(QueryRewriteProperty, out var rewrite);
        return new GeneratorSettings(
            enabled is null || IsTrue(enabled),
            embedded is not null && IsTrue(embedded),
            Unsupported(identifier, version),
            rewrite is not null && IsTrue(rewrite));
    }

    private static bool IsTrue(string value) => string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);

    private static string? Unsupported(string? identifier, string? version)
    {
        if (identifier is null || string.IsNullOrWhiteSpace(identifier))
        {
            return null;
        }

        var supported = string.Equals(identifier, SupportedIdentifier, StringComparison.OrdinalIgnoreCase)
            && !IsBelowLowest(version);
        return supported ? null : (identifier + " " + version).TrimEnd();
    }

    private static bool IsBelowLowest(string? version)
    {
        if (version is null || !version.StartsWith("v", StringComparison.Ordinal))
        {
            return false;
        }

        var parts = version.Substring(1).Split('.');
        return parts.Length <= 2
            && IsNumber(parts[0], out var major)
            && IsNumber(parts[parts.Length - 1], out _)
            && major < LowestSupportedMajor;
    }

    private static bool IsNumber(string text, out int number) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number);
}
