using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

internal sealed partial class UpstreamMeasure(
    UpstreamProfile profile,
    string root,
    string work,
    ToolContext context,
    Func<UpstreamStep, ProcessResult> run)
{
    private readonly UpstreamRepository repository = new(root, run);

    public int Run(string package)
    {
        var before = repository.Status();
        Directory.CreateDirectory(work);
        var tree = Prepare();
        var dotnet = new UpstreamDotnet(work, package, run);
        var head = new UpstreamHead(
            profile.Branch,
            tree.RuntimeSha,
            tree.ArcadeSha,
            dotnet.Sdk(),
            package,
            repository.Head());
        var builds = Build(dotnet);
        UpstreamRun[] runs = builds.Problem is null
            ? [dotnet.Test(UpstreamDotnet.Off), dotnet.Test(UpstreamDotnet.On)]
            : [];
        Publish(head, builds, runs);
        Require(before, runs);
        return !builds.Off.Built && profile.MustBuild ? 1 : 0;
    }

    private static UpstreamBuilds Build(UpstreamDotnet dotnet)
    {
        var off = UpstreamBuildResult.From(dotnet.Build(UpstreamDotnet.Off));
        if (!off.Built)
        {
            return new UpstreamBuilds(off, null, null);
        }

        var result = dotnet.Build(UpstreamDotnet.On);
        var on = UpstreamBuildResult.From(result);
        var sites = UpstreamReport.Read(dotnet.Report, dotnet.Generated);
        return on.Built && sites is null ? throw Unreported(result) : new UpstreamBuilds(off, on, sites);
    }

    private static ToolFailure Unreported(ProcessResult result)
    {
        var causes = result.Output.Split('\n').Where(line => Unloaded().IsMatch(line)).Select(UpstreamText.OneLine);
        return new ToolFailure(string.Join(
            '\n',
            ["the build with the generator on succeeded without an interception report", .. causes.Distinct()]));
    }

    private UpstreamTree Prepare()
    {
        var folder = context.Variable(UpstreamFetch.FolderVariable);
        var tree = new UpstreamFetch(profile.Branch, work, run).Tree(folder);
        context.Output.WriteLine($"dotnet/runtime {profile.Branch}: {tree.RuntimeSha}");
        context.Output.WriteLine($"dotnet/arcade {profile.Branch}: {tree.ArcadeSha}");
        var compile = UpstreamCompileList.Read(tree.Runtime);
        foreach (var item in compile.Skipped)
        {
            context.Output.WriteLine($"glue: skipped {UpstreamText.OneLine(item)}");
        }

        UpstreamGlue.Write(root, work, tree.Arcade, UpstreamPackages.For(profile, root), compile);
        return tree;
    }

    private void Publish(UpstreamHead head, UpstreamBuilds builds, UpstreamRun[] runs)
    {
        var tests = runs is [var off, var on] ? UpstreamComparison.Of(off, on, UpstreamClassified.Table) : null;
        var result = new UpstreamResult(head, builds, tests);
        ManifestFiles.Write(work, "result.json", result);
        StepSummary.Publish(UpstreamSummary.Text(result), context);
    }

    private void Require(string before, UpstreamRun[] runs)
    {
        var problems = new List<string>();
        if (runs.Any(tests => tests.Cases.Count == 0))
        {
            problems.Add("a test run gave no result");
        }

        if (repository.Status() != before)
        {
            problems.Add("the run changed the working tree of the repository");
        }

        if (problems.Count > 0)
        {
            throw new ToolFailure($"upstream-linq: {string.Join("; ", problems)}");
        }
    }

    [GeneratedRegex("CS8032|CS8785|AD0001")]
    private static partial Regex Unloaded();
}
