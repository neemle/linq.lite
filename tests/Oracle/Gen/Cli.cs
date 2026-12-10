using System.Text;

namespace LinqLite.Oracle;

public static class Cli
{
    public static int Run(string[] args, TextWriter output)
    {
        var program = OracleProgram.Build();
        var path = args.Length > 0 ? args[0] : DefaultPath();
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllText(path, program.Source, new UTF8Encoding(false));
        output.WriteLine(program.Chains + " " + program.Interceptors);
        return 0;
    }

    private static string DefaultPath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "LinqLite.slnx")))
        {
            directory = directory.Parent;
        }

        return Path.Combine(directory?.FullName ?? throw new DirectoryNotFoundException("LinqLite.slnx not found above the generator output"), "tests", "Oracle", "Out", "OracleProgram.cs");
    }
}
