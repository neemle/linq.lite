using System.IO;

namespace Neemle.LinqLite.Tools;

internal sealed class StartupSourcesCommand(ToolContext? context = null) : ICommand
{
    public string Name => "startup-sources";

    public int Run(string[] args)
    {
        if (args.Length != 0)
        {
            throw new ToolFailure("usage: startup-sources");
        }

        var project = Path.Join(RepoRoot.Find(), "tests", "Startup");
        StartupSources.Write(project);
        (context ?? ToolContext.Process).Output.WriteLine($"wrote the start-up programs under {project}");
        return 0;
    }
}
