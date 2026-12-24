using System;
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
    public int Run(string package)
    {
        Directory.CreateDirectory(work);
        Prepare();
        var builds = Build(new UpstreamDotnet(work, package, run));
        StepSummary.Publish(UpstreamSummary.Text(profile.Branch, builds), context);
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

    private void Prepare()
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
    }

    [GeneratedRegex("CS8032|CS8785|AD0001")]
    private static partial Regex Unloaded();
}
