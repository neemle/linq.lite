using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed class CheckWorkflowCommand(TextWriter? error = null) : ICommand
{
    private const string Workflow = ".github/workflows/ci.yml";

    public string Name => "check-workflow";

    public int Run(string[] args)
    {
        if (args.Length > 1)
        {
            (error ?? Console.Error).WriteLine("usage: check-workflow [repository root]");
            return 2;
        }

        return Execute(args.Length == 1 ? args[0] : RepoRoot.Find());
    }

    public int Execute(string root)
    {
        var path = Path.Join(root, Workflow);
        if (!File.Exists(path))
        {
            throw new ToolFailure($"check-workflow: no {Workflow} under {root}");
        }

        var problems = WorkflowRules.Problems(Workflow, File.ReadAllLines(path))
            .Concat(Workflows(root, WorkflowRules.Deletions))
            .Concat(Workflows(root, ShellRules.Steps))
            .Concat(Workflows(root, RunnerRules.Problems))
            .Concat(Images(root))
            .Concat(ShellRules.Scripts(root))
            .ToList();
        problems.ForEach((error ?? Console.Error).WriteLine);
        return problems.Count == 0 ? 0 : 1;
    }

    private static IEnumerable<string> Workflows(string root, Func<string, string[], IEnumerable<string>> rule)
    {
        return SourceFiles.List(root, ".github")
            .Where(file => Path.GetExtension(file) is ".yml" or ".yaml")
            .SelectMany(file => rule(file, File.ReadAllLines(Path.Join(root, file))));
    }

    private static IEnumerable<string> Images(string root)
    {
        return SourceFiles.List(root, "*Dockerfile")
            .SelectMany(file => ShellRules.Images(file, File.ReadAllLines(Path.Join(root, file))));
    }
}
