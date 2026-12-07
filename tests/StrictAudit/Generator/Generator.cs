using Microsoft.CodeAnalysis;

// Test source generator (compiled from the SDK's Roslyn assemblies, no package). GenMode "linq": emits a class whose method calls framework LINQ.
// GenMode "type": emits a type that user code calls LINQ on, and no LINQ itself.
[Generator]
public sealed class AuditFixtureGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        context.RegisterPostInitializationOutput(output => { });
        context.RegisterSourceOutput(context.AnalyzerConfigOptionsProvider, (output, options) =>
        {
            options.GlobalOptions.TryGetValue("build_property.GenMode", out var mode);
            if (mode == "linq")
                output.AddSource("Emitted.g.cs", "namespace Gen { public static class Emitted { public static int[] Make(int[] values) => System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Where(values, x => x > 1)); } }");
            else if (mode == "type")
                output.AddSource("Box.g.cs", "namespace Gen { public sealed class Box { public int[] Items { get; } = new[] { 1, 2, 3 }; } }");
        });
    }
}
