using System.Text;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

internal static class RewriteCommand
{
    internal static int Run(string[] args)
    {
        try { return Rewrite(args); }
        catch (Exception ex) { Console.Error.WriteLine($"LL9001: rewrite failed: {ex.Message}"); Invalidate(args); return 1; }
    }

    // A Strict build that fails here must not leave anything a later build could take for a successful result: the manifest, the report, and the build products the MSBuild target
    // listed in stale.txt (the intermediate assembly and the output assembly, each with its PDB). Best effort, never throws (the same cleanup as the final audit).
    private static void Invalidate(string[] args)
    {
        if (args.Length < 2 || args[0] != "Strict") return;
        try
        {
            var output = Path.GetFullPath(args[1]);
            var paths = new List<string> { Path.Combine(output, "sources.txt"), Path.Combine(output, "report.json") };
            var list = Path.Combine(output, "stale.txt");
            if (File.Exists(list))
                foreach (var line in File.ReadAllLines(list).Where(l => !string.IsNullOrWhiteSpace(l))) { paths.Add(line); paths.Add(Path.ChangeExtension(line, ".pdb")); }
            Audit.Invalidate(paths);
        }
        catch (Exception ex) { Console.Error.WriteLine($"warning LL9001: could not invalidate previous results: {ex.Message}"); }
    }

    private static int Rewrite(string[] args)
    {
        if (args.Length < 6 || !args[3].StartsWith("NULLABLE=", StringComparison.Ordinal) || args[0] is not ("Soft" or "Strict"))
        {
            Console.Error.WriteLine("Usage: rewrite Soft|Strict output-directory refs-file NULLABLE=setting defines source...");
            return 2;
        }
        var output = Path.GetFullPath(args[1]);
        Directory.CreateDirectory(output);
        // A failed invocation must never leave a usable previous manifest.
        var manifest = Path.Combine(output, "sources.txt");
        File.Delete(manifest);
        var parse = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.CSharp14)
            .WithPreprocessorSymbols(args[4].Split(new[] { ';', ',', ' ' }, StringSplitOptions.RemoveEmptyEntries));
        var paths = args.Skip(5).Select(Path.GetFullPath).Distinct(StringComparer.Ordinal).ToArray();
        var trees = paths.Select(p => CSharpSyntaxTree.ParseText(File.ReadAllText(p), parse, p, Encoding.UTF8)).ToArray();
        var references = File.ReadAllLines(args[2]).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct(StringComparer.Ordinal)
            .Select(p => MetadataReference.CreateFromFile(p)).ToArray();
        var compilation = CSharpCompilation.Create("LinqLiteConsumer", trees, references,
            new CSharpCompilationOptions(trees.Any(t => t.GetRoot().DescendantNodes().OfType<GlobalStatementSyntax>().Any()) ? OutputKind.ConsoleApplication : OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        var engine = new RewriteEngine(compilation, parse, args[0]);
        engine.Run();
        compilation = engine.Compilation;
        Console.WriteLine(QueryPlanner.CostLine());
        var helpers = engine.Helpers;
        var records = engine.Records;
        if (args[0] == "Strict")
        {
            var failures = engine.StrictFailures();
            if (failures.Count != 0) { foreach (var failure in failures) Console.Error.WriteLine(failure); Invalidate(args); return 1; }
        }
        // The consumer's own nullable setting, stated in the file: a rewritten source lives under obj/ and the compiler can treat it as generated code, whose nullable context is disabled, so a user's `?` annotation would warn (CS8669, an error with warnings as errors) without it.
        var nullableHeader = args[3]["NULLABLE=".Length..].Trim().ToLowerInvariant() switch { "enable" => "#nullable enable\n", "annotations" => "#nullable enable annotations\n", "warnings" => "#nullable enable warnings\n", _ => "" };
        var resultPaths = new List<string>();
        var index = 0;
        foreach (var tree in compilation.SyntaxTrees)
        {
            var path = Path.Combine(output, $"source{index++:D4}.rewritten.cs");
            // #line maps consumer source to the original document; generated helpers retain their own document.
            var originalPath = tree.FilePath.Replace("\\", "\\\\").Replace("\"", "\\\"");
            File.WriteAllText(path, nullableHeader + $"#line 1 \"{originalPath}\"\n" + tree.GetRoot().ToFullString(), new UTF8Encoding(false));
            resultPaths.Add(path);
        }
        var generatedPath = Path.Combine(output, "LinqLiteGenerated.rewritten.cs");
        File.WriteAllText(generatedPath, "#pragma warning disable CS0162, CS0164, CS0219\n" + engine.GeneratedSource(helpers), new UTF8Encoding(false));
        resultPaths.Add(generatedPath);
        File.WriteAllText(Path.Combine(output, "report.json"), JsonSerializer.Serialize(new { schema = 1, mode = args[0], finalAudit = "pending", queries = records }, new JsonSerializerOptions { WriteIndented = true }) + "\n");
        File.WriteAllLines(manifest, resultPaths);
        return 0;
    }
}
