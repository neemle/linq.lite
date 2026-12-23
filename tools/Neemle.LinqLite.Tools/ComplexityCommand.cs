using System;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed class ComplexityCommand : ICommand
{
    private const int Limit = 10;

    public string Name => "complexity";

    public static int Execute(string root, TextWriter output)
    {
        try
        {
            return Report(root, output);
        }
        catch (ToolFailure failure)
        {
            output.WriteLine($"complexity: {failure.Message}");
            return 2;
        }
    }

    public int Run(string[] args)
    {
        if (args.Length > 1)
        {
            Console.Out.WriteLine("usage: complexity [repository root]");
            return 2;
        }

        return Execute(args.Length == 1 ? args[0] : RepoRoot.Find(), Console.Out);
    }

    private static int Report(string root, TextWriter output)
    {
        var sources = SourceFiles.CSharp(root);
        SourceFiles.RequireSome(sources, root);
        var over = sources
            .SelectMany(path => FunctionReader.Read(SyntaxSources.Read(root, path))
                .Where(function => function.Complexity > Limit)
                .OrderBy(function => function.FirstLine)
                .Select(function => ComplexityReport.Line(path, function, Limit)))
            .ToList();
        over.ForEach(output.WriteLine);
        var verdict = over.Count == 0 ? "ok" : $"{over.Count} function(s) over the limit of {Limit}";
        output.WriteLine($"complexity: {verdict}");
        return over.Count == 0 ? 0 : 1;
    }
}
