using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

// The command line, the report and the exit code of the commands that compare a table with the upstream files.
internal static class UnitsReport
{
    public static int Execute(string name, string[] args, TextWriter output, Func<IEnumerable<string>> differences)
    {
        try
        {
            RequireUsable(name, args);
            var lines = differences().Order(StringComparer.Ordinal).ToList();
            lines.ForEach(output.WriteLine);
            var verdict = lines.Count == 0 ? "ok" : $"{lines.Count} difference(s) with {args[0]}";
            output.WriteLine($"{name}: {verdict}");
            return lines.Count == 0 ? 0 : 1;
        }
        catch (Exception failure) when (failure is ToolFailure or IOException or UnauthorizedAccessException)
        {
            output.WriteLine($"{name}: {failure.Message}");
            return 2;
        }
    }

    private static void RequireUsable(string name, string[] args)
    {
        var folder = args.Length == 3 && args[1] == "--from";
        var blank = args.Any(string.IsNullOrWhiteSpace);
        if (args.Length < 2 || blank || (!folder && args.Any(arg => arg.StartsWith('-'))))
        {
            throw new ToolFailure($"usage: {name} <document> <branch>... | {name} <document> --from <folder>");
        }
    }
}
