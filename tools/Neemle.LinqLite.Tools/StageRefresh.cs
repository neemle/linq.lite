using System;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed class StageRefresh(PinsRegistry registry, TextWriter output)
{
    private const int Attempts = 8;

    public SdkStage Run(SdkStage stage)
    {
        var floating = registry.Digest(stage, stage.Floating);
        var tag = ExactTag(stage, floating);
        var next = stage with { Tag = tag, Digest = floating };
        if (next.Release != stage.Release)
        {
            output.WriteLine(
                $"sdk-{stage.Channel}: {stage.Floating} is now {tag}, another Alpine release than {stage.Tag}; "
                + "not changed, an identity change is the owner's");
            return stage;
        }

        output.WriteLine(
            next == stage
                ? $"sdk-{stage.Channel}: unchanged"
                : $"sdk-{stage.Channel}: {stage.Render()}{Environment.NewLine}  -> {next.Render()}");
        return next;
    }

    private string ExactTag(SdkStage stage, string floating)
    {
        var candidates = stage.Siblings(registry.Tags(stage)).Take(Attempts);
        return candidates.FirstOrDefault(tag => registry.Digest(stage, tag) == floating)
            ?? throw new FormatException(
                $"no exact tag among the newest {Attempts} of {stage.Floating} has its digest");
    }
}
