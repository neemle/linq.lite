namespace LinqLite.Integration.Tests;

// The demo as its build compiles it: every source of samples/Demo, and the usings its project file implies.
internal static class DemoProgram
{
    private const string ImplicitUsings = """
        global using System;
        global using System.Collections.Generic;
        global using System.IO;
        global using System.Linq;
        global using System.Net.Http;
        global using System.Threading;
        global using System.Threading.Tasks;
        """;

    public static IReadOnlyList<string> Sources() =>
    [
        .. Directory.EnumerateFiles(Path.Join(RepoRoot.Find(), "samples", "Demo"), "*.cs")
            .Order(StringComparer.Ordinal)
            .Select(File.ReadAllText),
        ImplicitUsings,
    ];
}
