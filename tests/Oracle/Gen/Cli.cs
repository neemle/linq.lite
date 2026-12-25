using System.Text;
using Neemle.LinqLite.Tools;

namespace LinqLite.Oracle;

public static class Cli
{
    public static int Run(string[] args, TextWriter output) => Run(args, output, []);

    public static int Run(string[] args, TextWriter output, IReadOnlyCollection<string> droppedEntries)
    {
        try
        {
            return Write(CliArguments.Parse(args), output, droppedEntries);
        }
        catch (ToolFailure e)
        {
            output.WriteLine("arguments: " + e.Message);
            return 1;
        }
        catch (FamilyNotWholeException e)
        {
            output.WriteLine("sampling: " + e.Message);
            return 1;
        }
    }

    private static int Write(CliArguments arguments, TextWriter output, IReadOnlyCollection<string> droppedEntries)
    {
        if (!Covered(output, droppedEntries))
        {
            return 1;
        }

        var program = OracleProgram.Build(OracleSet.Default, arguments.Shard ?? OracleShardLine.Whole);
        Save(arguments.Path ?? DefaultPath(), program.Source);
        if (arguments.Ids is { } ids)
        {
            Save(ids, program.Ids.Select(id => id + "\n"));
        }

        if (arguments.Shard is { } shard)
        {
            output.WriteLine(OracleShardLine.Of(shard));
            if (shard.Count > 1)
            {
                output.WriteLine(OracleShardLine.WholeRecords(program.WholeRecords));
            }
        }

        Print(output, program);
        return 0;
    }

    internal static void Save(string path, IEnumerable<string> chunks)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using var file = new StreamWriter(path, false, new UTF8Encoding(false));
        foreach (var chunk in chunks)
        {
            file.Write(chunk);
        }
    }

    private static bool Covered(TextWriter output, IReadOnlyCollection<string> droppedEntries)
    {
        var uncovered = Coverage.Uncovered(droppedEntries);
        output.WriteLine("coverage: " + Coverage.Required().Count + " emitter branches, " + uncovered.Count
            + " uncovered");
        foreach (var branch in uncovered)
        {
            output.WriteLine("coverage: uncovered " + branch);
        }

        return uncovered.Count == 0;
    }

    private static void Print(TextWriter output, OracleProgram program)
    {
        foreach (var mode in program.Modes)
        {
            output.WriteLine(mode);
        }

        foreach (var refusal in program.Refusals)
        {
            output.WriteLine("refused " + refusal);
        }

        var counts = new[]
        {
            program.Chains,
            program.Interceptors,
            program.Intercepted,
            program.Refused,
            program.Records,
        };
        output.WriteLine(string.Join(" ", counts));
    }

    private static string DefaultPath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Join(directory.FullName, "LinqLite.slnx")))
        {
            directory = directory.Parent;
        }

        return Path.Join(directory?.FullName ?? throw new DirectoryNotFoundException(
            "LinqLite.slnx not found above the generator output"), "tests", "Oracle", "Out", "OracleProgram.cs");
    }
}
