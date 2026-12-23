using System.Text;

namespace LinqLite.Oracle;

public static class Cli
{
    public static int Run(string[] args, TextWriter output) => Run(args, output, []);

    public static int Run(string[] args, TextWriter output, IReadOnlyCollection<string> droppedEntries)
    {
        try
        {
            return Write(args, output, droppedEntries);
        }
        catch (FamilyNotWholeException e)
        {
            output.WriteLine("sampling: " + e.Message);
            return 1;
        }
    }

    private static int Write(string[] args, TextWriter output, IReadOnlyCollection<string> droppedEntries)
    {
        var uncovered = Coverage.Uncovered(droppedEntries);
        output.WriteLine("coverage: " + Coverage.Required().Count + " emitter branches, " + uncovered.Count
            + " uncovered");
        foreach (var branch in uncovered)
        {
            output.WriteLine("coverage: uncovered " + branch);
        }

        if (uncovered.Count > 0)
        {
            return 1;
        }

        var program = OracleProgram.Build();
        var path = args.Length > 0 ? args[0] : DefaultPath();
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllText(path, program.Source, new UTF8Encoding(false));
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
        return 0;
    }

    private static string DefaultPath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "LinqLite.slnx")))
        {
            directory = directory.Parent;
        }

        return Path.Combine(directory?.FullName ?? throw new DirectoryNotFoundException(
            "LinqLite.slnx not found above the generator output"), "tests", "Oracle", "Out", "OracleProgram.cs");
    }
}
