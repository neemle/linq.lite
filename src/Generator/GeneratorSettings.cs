using System;
using System.Threading;
using Microsoft.CodeAnalysis.Diagnostics;

namespace LinqLite.Generator;

internal readonly record struct GeneratorSettings(bool Enabled, bool Embedded)
{
    public const string EnabledProperty = "build_property.LinqLiteEnabled";

    public const string EmbeddedProperty = "build_property.LinqLiteEmbedded";

    public bool Active => Enabled && !Embedded;

    public static GeneratorSettings From(AnalyzerConfigOptionsProvider provider, CancellationToken cancellationToken)
    {
        provider.GlobalOptions.TryGetValue(EnabledProperty, out var enabled);
        provider.GlobalOptions.TryGetValue(EmbeddedProperty, out var embedded);
        return new GeneratorSettings(enabled is null || IsTrue(enabled), embedded is not null && IsTrue(embedded));
    }

    private static bool IsTrue(string value) => string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
}
